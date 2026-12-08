#include "Database.h"

#using <System.dll>
#using <System.Data.dll>

namespace AeroEasePassenger {

	using namespace System;
	using namespace System::Data;
	using namespace System::Data::Odbc;
	using namespace System::Text::RegularExpressions;
	using namespace System::Security::Cryptography;
	using namespace System::Text;
	using namespace System::Diagnostics;
	using namespace System::Collections::Generic;
	using namespace System::IO;

	static const int SCHEMA_VERSION = 2;

	ref class OdbcCache abstract sealed {
	public:
		static String^ Driver = nullptr;
	};

	static String^ BuildOdbc(bool master, String^ driver) {
		String^ db = master ? L"mysql" : L"aeroease_passenger";
		return L"Driver={" + driver + L"};Server=127.0.0.1;Port=3306;Database=" + db + L";User=root;Password=;CharSet=utf8mb4;";
	}

	static OdbcConnection^ OpenOdbc(bool master) {
		array<String^>^ drivers = gcnew array<String^>{
			L"MySQL ODBC 9.7 Unicode Driver",
			L"MySQL ODBC 8.4 Unicode Driver",
			L"MySQL ODBC 8.3 Unicode Driver",
			L"MySQL ODBC 8.0 Unicode Driver",
			L"MySQL ODBC 5.3 Unicode Driver"
		};
		if (OdbcCache::Driver != nullptr) {
			OdbcConnection^ fast = gcnew OdbcConnection(BuildOdbc(master, OdbcCache::Driver));
			fast->Open();
			return fast;
		}
		Exception^ last = nullptr;
		for each (String^ driver in drivers) {
			try {
				OdbcConnection^ con = gcnew OdbcConnection(BuildOdbc(master, driver));
				con->Open();
				OdbcCache::Driver = driver;
				return con;
			}
			catch (Exception^ ex) {
				last = ex;
			}
		}
		if (last != nullptr) throw gcnew InvalidOperationException(
			L"MariaDB ODBC driver is missing. Install MySQL Connector/ODBC, or use XAMPP with the MySQL ODBC Unicode driver.\r\n\r\n" + last->Message);
		throw gcnew InvalidOperationException(L"MariaDB ODBC driver is missing. Install MySQL Connector/ODBC.");
	}

	ref class ConnGuard {
		OdbcConnection^ con;
	public:
		ConnGuard(bool master) {
			con = OpenOdbc(master);
		}
		~ConnGuard() {
			if (con != nullptr) {
				con->Close();
				con = nullptr;
			}
		}
		OdbcConnection^ Get() { return con; }
	};

	static String^ Hex(array<Byte>^ data) {
		StringBuilder^ sb = gcnew StringBuilder(data->Length * 2);
		for (int i = 0; i < data->Length; i++) sb->AppendFormat(L"{0:x2}", data[i]);
		return sb->ToString();
	}

	static array<Byte>^ FromHex(String^ hex) {
		array<Byte>^ data = gcnew array<Byte>(hex->Length / 2);
		for (int i = 0; i < data->Length; i++)
			data[i] = Convert::ToByte(hex->Substring(i * 2, 2), 16);
		return data;
	}

	static void MakeHash(String^ password, String^% saltHex, String^% hashHex) {
		String^ secret = password == nullptr ? L"" : password->Trim();
		array<Byte>^ salt = gcnew array<Byte>(16);
		RNGCryptoServiceProvider^ rng = gcnew RNGCryptoServiceProvider();
		rng->GetBytes(salt);
		delete rng;
		Rfc2898DeriveBytes^ pbk = gcnew Rfc2898DeriveBytes(secret, salt, 10000);
		array<Byte>^ hash = pbk->GetBytes(32);
		delete pbk;
		saltHex = Hex(salt);
		hashHex = Hex(hash);
	}

	static bool CheckHash(String^ password, String^ saltHex, String^ hashHex) {
		if (String::IsNullOrWhiteSpace(password) || String::IsNullOrWhiteSpace(saltHex) || String::IsNullOrWhiteSpace(hashHex))
			return false;
		saltHex = saltHex->Trim();
		hashHex = hashHex->Trim();
		if (saltHex->Length < 16 || hashHex->Length < 32 || saltHex->Length % 2 != 0 || hashHex->Length % 2 != 0)
			return false;
		array<Byte>^ salt = FromHex(saltHex);
		Rfc2898DeriveBytes^ pbk = gcnew Rfc2898DeriveBytes(password->Trim(), salt, 10000);
		array<Byte>^ actual = pbk->GetBytes(32);
		delete pbk;
		array<Byte>^ expect = FromHex(hashHex);
		if (actual->Length != expect->Length) return false;
		int diff = 0;
		for (int i = 0; i < actual->Length; i++) diff |= actual[i] ^ expect[i];
		return diff == 0;
	}

	static String^ Dialect(String^ text) {
		text = text->Replace(L"; SELECT CAST(SCOPE_IDENTITY() AS INT)", L"");
		text = text->Replace(L"GETDATE()", L"NOW()");
		text = text->Replace(L"DATEADD(minute, -20, NOW())", L"DATE_SUB(NOW(), INTERVAL 20 MINUTE)");
		text = text->Replace(L"dbo.", L"");
		text = text->Replace(L"N'", L"'");
		text = text->Replace(L"NVARCHAR(MAX)", L"TEXT");
		text = text->Replace(L"NVARCHAR(20)", L"CHAR(20)");
		text = text->Trim();
		while (text->EndsWith(L";")) text = text->Substring(0, text->Length - 1)->Trim();
		return text;
	}

	static void FinalizeCmd(OdbcCommand^ cmd) {
		if (cmd == nullptr || cmd->CommandText == nullptr) return;
		if (cmd->CommandText->IndexOf(L"@") < 0 && cmd->CommandText->IndexOf(L"GETDATE()") < 0 && cmd->CommandText->IndexOf(L"N'") < 0 && cmd->CommandText->IndexOf(L"dbo.") < 0)
			return;
		String^ text = Dialect(cmd->CommandText);
		Regex^ rx = gcnew Regex(L"@[A-Za-z_][A-Za-z0-9_]*");
		MatchCollection^ matches = rx->Matches(text);
		if (matches->Count > 0) {
			array<OdbcParameter^>^ copies = gcnew array<OdbcParameter^>(matches->Count);
			for (int i = 0; i < matches->Count; i++) {
				String^ name = matches[i]->Value;
				OdbcParameter^ source = cmd->Parameters[name];
				OdbcParameter^ copy = gcnew OdbcParameter(name, source->OdbcType);
				copy->Size = source->Size;
				copy->Precision = source->Precision;
				copy->Scale = source->Scale;
				copy->Value = source->Value;
				copies[i] = copy;
			}
			cmd->Parameters->Clear();
			for each (OdbcParameter^ copy in copies) cmd->Parameters->Add(copy);
			text = rx->Replace(text, L"?");
		}
		cmd->CommandText = text;
	}

	static int ExecCmd(OdbcCommand^ cmd) {
		FinalizeCmd(cmd);
		return cmd->ExecuteNonQuery();
	}

	static Object^ ScalarCmd(OdbcCommand^ cmd) {
		FinalizeCmd(cmd);
		return cmd->ExecuteScalar();
	}

	static OdbcDataReader^ ReadCmd(OdbcCommand^ cmd) {
		FinalizeCmd(cmd);
		return cmd->ExecuteReader();
	}

	static OdbcDataAdapter^ Adapt(OdbcCommand^ cmd) {
		FinalizeCmd(cmd);
		return gcnew OdbcDataAdapter(cmd);
	}

	static int ExecuteInsert(OdbcCommand^ cmd) {
		ExecCmd(cmd);
		OdbcCommand^ id = gcnew OdbcCommand(L"SELECT LAST_INSERT_ID()", cmd->Connection);
		if (cmd->Transaction != nullptr) id->Transaction = cmd->Transaction;
		return Convert::ToInt32(id->ExecuteScalar());
	}

	static void Exec(OdbcConnection^ con, String^ sql) {
		OdbcCommand^ cmd = gcnew OdbcCommand(sql, con);
		cmd->CommandTimeout = 120;
		ExecCmd(cmd);
	}

	static void ExecTx(OdbcConnection^ con, OdbcTransaction^ tx, String^ sql) {
		OdbcCommand^ cmd = gcnew OdbcCommand(sql, con, tx);
		cmd->CommandTimeout = 120;
		ExecCmd(cmd);
	}

	static Object^ Scalar(OdbcConnection^ con, String^ sql) {
		OdbcCommand^ cmd = gcnew OdbcCommand(sql, con);
		cmd->CommandTimeout = 60;
		return ScalarCmd(cmd);
	}

	static bool TableExists(OdbcConnection^ con, String^ name) {
		OdbcCommand^ cmd = gcnew OdbcCommand(
			L"SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = DATABASE() AND LOWER(table_name) = LOWER(@n)", con);
		cmd->Parameters->Add(L"@n", OdbcType::VarChar, 128)->Value = name;
		return Convert::ToInt32(ScalarCmd(cmd)) > 0;
	}

	static String^ Cell(OdbcDataReader^ rd, String^ name) {
		int i = rd->GetOrdinal(name);
		if (rd->IsDBNull(i)) return L"";
		return Convert::ToString(rd->GetValue(i))->Trim();
	}

	static int AsInt(OdbcDataReader^ rd, int i) {
		return Convert::ToInt32(rd->GetValue(i));
	}

	static String^ AsText(OdbcDataReader^ rd, int i) {
		if (rd->IsDBNull(i)) return L"";
		return Convert::ToString(rd->GetValue(i))->Trim();
	}

	static Decimal AsMoney(OdbcDataReader^ rd, int i) {
		return Convert::ToDecimal(rd->GetValue(i));
	}

	static DateTime AsWhen(OdbcDataReader^ rd, int i) {
		return Convert::ToDateTime(rd->GetValue(i));
	}

	static String^ RandomCode(int length) {
		String^ alphabet = L"ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
		Random^ random = gcnew Random(Guid::NewGuid().GetHashCode());
		StringBuilder^ sb = gcnew StringBuilder(length);
		for (int i = 0; i < length; i++) sb->Append(alphabet[random->Next(alphabet->Length)]);
		return sb->ToString();
	}

	static bool SafeBak(String^ path) {
		if (String::IsNullOrWhiteSpace(path)) return false;
		if (!path->EndsWith(L".sql", StringComparison::OrdinalIgnoreCase)) return false;
		if (path->IndexOf(L"'") >= 0 || path->IndexOf(L"\"") >= 0 || path->IndexOf(L";") >= 0 || path->IndexOf(L"--") >= 0) return false;
		if (path->IndexOf(L"&") >= 0 || path->IndexOf(L"|") >= 0) return false;
		return true;
	}

	String^ Database::AppConnectionString() {
		String^ driver = OdbcCache::Driver == nullptr ? L"MySQL ODBC 9.7 Unicode Driver" : OdbcCache::Driver;
		return BuildOdbc(false, driver);
	}

	String^ Database::Friendly(Exception^ ex) {
		OdbcException^ sql = dynamic_cast<OdbcException^>(ex);
		if (sql != nullptr) {
			String^ message = sql->Message == nullptr ? L"" : sql->Message;
			if (message->IndexOf(L"Duplicate", StringComparison::OrdinalIgnoreCase) >= 0) return L"That record already exists.";
			if (message->IndexOf(L"foreign key", StringComparison::OrdinalIgnoreCase) >= 0) return L"This record is still linked to another record.";
			return L"The database could not finish that step. Nothing was left half-saved.";
		}
		return L"That step was interrupted. Please try again.";
	}

	void Database::Audit(String^ actor, String^ action, String^ entity, String^ entityId, String^ details) {
		try {
			ConnGuard guard(false);
			OdbcCommand^ cmd = gcnew OdbcCommand(
				L"INSERT INTO AuditLog (actor, action, entity_name, entity_id, details, created_at) "
				L"VALUES (@actor, @action, @entity, @id, @details, GETDATE())", guard.Get());
			cmd->Parameters->Add(L"@actor", OdbcType::NVarChar, 120)->Value = actor == nullptr ? L"system" : actor;
			cmd->Parameters->Add(L"@action", OdbcType::NVarChar, 80)->Value = action;
			cmd->Parameters->Add(L"@entity", OdbcType::NVarChar, 60)->Value = entity;
			cmd->Parameters->Add(L"@id", OdbcType::NVarChar, 40)->Value = entityId == nullptr ? L"" : entityId;
			String^ note = details == nullptr ? L"" : details;
			if (note->Length > 380) note = note->Substring(0, 380);
			cmd->Parameters->Add(L"@details", OdbcType::NVarChar, 400)->Value = note;
			ExecCmd(cmd);
		}
		catch (Exception^) {
		}
	}

	static void EnsureLocalDb() {
		try {
			ConnGuard probe(true);
			return;
		}
		catch (Exception^ ex) {
			String^ message = ex->Message == nullptr ? L"" : ex->Message;
			bool down = message->IndexOf(L"connect", StringComparison::OrdinalIgnoreCase) >= 0
				|| message->IndexOf(L"refused", StringComparison::OrdinalIgnoreCase) >= 0;
			if (!down) throw;
		}
		String^ starter = L"C:\\xampp\\mysql_start.bat";
		if (!File::Exists(starter)) throw gcnew InvalidOperationException(L"XAMPP MySQL is not running. Start MySQL in the XAMPP Control Panel, then open AeroEase again.");
		ProcessStartInfo^ info = gcnew ProcessStartInfo();
		info->FileName = starter;
		info->WorkingDirectory = L"C:\\xampp";
		info->CreateNoWindow = true;
		info->UseShellExecute = false;
		Process^ process = Process::Start(info);
		if (process != nullptr) process->WaitForExit(20000);
		System::Threading::Thread::Sleep(2500);
	}

	static void EnsureCreated() {
		ConnGuard master(true);
		Exec(master.Get(),
			L"CREATE DATABASE IF NOT EXISTS aeroease_passenger CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci");
	}

	static void DropDatabase() {
		OdbcConnection::ReleaseObjectPool();
		ConnGuard master(true);
		Exec(master.Get(), L"DROP DATABASE IF EXISTS aeroease_passenger");
		Exec(master.Get(), L"CREATE DATABASE aeroease_passenger CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci");
	}

	static void CreateSchema(OdbcConnection^ con) {
		Exec(con,
			L"CREATE TABLE Airport ("
			L"airport_id INT AUTO_INCREMENT PRIMARY KEY, airport_code VARCHAR(3) NOT NULL UNIQUE, "
			L"airport_name VARCHAR(120) NOT NULL, city VARCHAR(80) NOT NULL, country VARCHAR(80) NOT NULL) ENGINE=InnoDB");
		Exec(con,
			L"CREATE TABLE Aircraft ("
			L"aircraft_id INT AUTO_INCREMENT PRIMARY KEY, registration_no VARCHAR(20) NOT NULL, "
			L"model VARCHAR(50) NOT NULL, seat_capacity INT NOT NULL) ENGINE=InnoDB");
		Exec(con,
			L"CREATE TABLE Destination ("
			L"destination_id INT AUTO_INCREMENT PRIMARY KEY, title VARCHAR(80) NOT NULL, region VARCHAR(80) NOT NULL, "
			L"airport_code VARCHAR(3) NOT NULL, from_code VARCHAR(3) NOT NULL, blurb VARCHAR(300) NOT NULL, "
			L"image_file VARCHAR(120) NULL, sort_order INT NOT NULL) ENGINE=InnoDB");
		Exec(con,
			L"CREATE TABLE Customer ("
			L"customer_id INT AUTO_INCREMENT PRIMARY KEY, full_name VARCHAR(120) NOT NULL, email VARCHAR(120) NOT NULL UNIQUE, "
			L"phone VARCHAR(30) NOT NULL, password_hash VARCHAR(128) NOT NULL, password_salt VARCHAR(64) NOT NULL, "
			L"profile_picture_url VARCHAR(250) NULL, status VARCHAR(20) NOT NULL, created_at DATETIME NOT NULL DEFAULT NOW()) ENGINE=InnoDB");
		Exec(con,
			L"CREATE TABLE Admin ("
			L"admin_id INT AUTO_INCREMENT PRIMARY KEY, full_name VARCHAR(120) NOT NULL, email VARCHAR(120) NOT NULL UNIQUE, "
			L"password_hash VARCHAR(128) NOT NULL, password_salt VARCHAR(64) NOT NULL, role VARCHAR(40) NOT NULL) ENGINE=InnoDB");
		Exec(con,
			L"CREATE TABLE Flight ("
			L"flight_id INT AUTO_INCREMENT PRIMARY KEY, flight_number VARCHAR(10) NOT NULL, departure_time DATETIME NOT NULL, "
			L"arrival_time DATETIME NOT NULL, base_fare DECIMAL(10,2) NOT NULL, status VARCHAR(20) NOT NULL, "
			L"aircraft_id INT NOT NULL, origin_airport_id INT NOT NULL, destination_airport_id INT NOT NULL, "
			L"CONSTRAINT FK_Flight_Aircraft FOREIGN KEY (aircraft_id) REFERENCES Aircraft(aircraft_id), "
			L"CONSTRAINT FK_Flight_Origin FOREIGN KEY (origin_airport_id) REFERENCES Airport(airport_id), "
			L"CONSTRAINT FK_Flight_Dest FOREIGN KEY (destination_airport_id) REFERENCES Airport(airport_id)) ENGINE=InnoDB");
		Exec(con,
			L"CREATE TABLE Seat ("
			L"seat_id INT AUTO_INCREMENT PRIMARY KEY, seat_number VARCHAR(5) NOT NULL, seat_class VARCHAR(20) NOT NULL, "
			L"seat_status VARCHAR(20) NOT NULL, flight_id INT NOT NULL, locked_by INT NULL, locked_at DATETIME NULL, "
			L"CONSTRAINT UQ_Seat UNIQUE (flight_id, seat_number), "
			L"CONSTRAINT FK_Seat_Flight FOREIGN KEY (flight_id) REFERENCES Flight(flight_id)) ENGINE=InnoDB");
		Exec(con,
			L"CREATE TABLE Reservation ("
			L"reservation_id INT AUTO_INCREMENT PRIMARY KEY, pnr_code VARCHAR(8) NOT NULL UNIQUE, booking_date DATETIME NOT NULL, "
			L"reservation_status VARCHAR(20) NOT NULL, total_amount DECIMAL(12,2) NOT NULL, base_fare DECIMAL(12,2) NOT NULL, "
			L"taxes DECIMAL(12,2) NOT NULL, fees DECIMAL(12,2) NOT NULL, discount DECIMAL(12,2) NOT NULL, "
			L"promo_code VARCHAR(20) NULL, customer_id INT NOT NULL, seat_id INT NOT NULL, flight_id INT NOT NULL, "
			L"CONSTRAINT FK_Res_Customer FOREIGN KEY (customer_id) REFERENCES Customer(customer_id), "
			L"CONSTRAINT FK_Res_Seat FOREIGN KEY (seat_id) REFERENCES Seat(seat_id), "
			L"CONSTRAINT FK_Res_Flight FOREIGN KEY (flight_id) REFERENCES Flight(flight_id)) ENGINE=InnoDB");
		Exec(con,
			L"CREATE TABLE Passenger ("
			L"passenger_id INT AUTO_INCREMENT PRIMARY KEY, first_name VARCHAR(60) NOT NULL, last_name VARCHAR(60) NOT NULL, "
			L"date_of_birth DATE NOT NULL, nationality VARCHAR(60) NOT NULL, gender VARCHAR(20) NULL, "
			L"reservation_id INT NOT NULL, "
			L"CONSTRAINT FK_Pax_Res FOREIGN KEY (reservation_id) REFERENCES Reservation(reservation_id)) ENGINE=InnoDB");
		Exec(con,
			L"CREATE TABLE TravelDocument ("
			L"document_id INT AUTO_INCREMENT PRIMARY KEY, document_type VARCHAR(40) NOT NULL, document_number VARCHAR(40) NOT NULL, "
			L"verification_status VARCHAR(20) NOT NULL, uploaded_at DATETIME NOT NULL, passenger_id INT NOT NULL, "
			L"CONSTRAINT FK_Doc_Pax FOREIGN KEY (passenger_id) REFERENCES Passenger(passenger_id)) ENGINE=InnoDB");
		Exec(con,
			L"CREATE TABLE Payment ("
			L"payment_id INT AUTO_INCREMENT PRIMARY KEY, payment_reference VARCHAR(40) NOT NULL, amount DECIMAL(12,2) NOT NULL, "
			L"payment_method VARCHAR(30) NOT NULL, payment_status VARCHAR(20) NOT NULL, paid_at DATETIME NULL, "
			L"reservation_id INT NULL, "
			L"CONSTRAINT FK_Pay_Res FOREIGN KEY (reservation_id) REFERENCES Reservation(reservation_id)) ENGINE=InnoDB");
		Exec(con,
			L"CREATE TABLE Ticket ("
			L"ticket_id INT AUTO_INCREMENT PRIMARY KEY, ticket_number VARCHAR(20) NOT NULL UNIQUE, issued_at DATETIME NOT NULL, "
			L"ticket_status VARCHAR(20) NOT NULL, reservation_id INT NOT NULL, "
			L"CONSTRAINT FK_Ticket_Res FOREIGN KEY (reservation_id) REFERENCES Reservation(reservation_id)) ENGINE=InnoDB");
		Exec(con,
			L"CREATE TABLE Receipt ("
			L"receipt_id INT AUTO_INCREMENT PRIMARY KEY, receipt_number VARCHAR(30) NOT NULL UNIQUE, payment_id INT NULL, "
			L"reservation_id INT NOT NULL, amount DECIMAL(12,2) NOT NULL, status VARCHAR(20) NOT NULL, issued_at DATETIME NOT NULL) ENGINE=InnoDB");
		Exec(con,
			L"CREATE TABLE Insurance ("
			L"insurance_id INT AUTO_INCREMENT PRIMARY KEY, reservation_id INT NOT NULL UNIQUE, plan_name VARCHAR(60) NOT NULL, "
			L"premium DECIMAL(10,2) NOT NULL, status VARCHAR(20) NOT NULL, "
			L"CONSTRAINT FK_Ins_Res FOREIGN KEY (reservation_id) REFERENCES Reservation(reservation_id)) ENGINE=InnoDB");
		Exec(con,
			L"CREATE TABLE EmailLog ("
			L"email_id INT AUTO_INCREMENT PRIMARY KEY, recipient VARCHAR(120) NOT NULL, subject VARCHAR(200) NOT NULL, "
			L"body TEXT NOT NULL, sent_at DATETIME NOT NULL, reservation_id INT NULL) ENGINE=InnoDB");
		Exec(con,
			L"CREATE TABLE AuditLog ("
			L"audit_id INT AUTO_INCREMENT PRIMARY KEY, actor VARCHAR(120) NOT NULL, action VARCHAR(80) NOT NULL, "
			L"entity_name VARCHAR(60) NOT NULL, entity_id VARCHAR(40) NULL, details VARCHAR(400) NULL, "
			L"created_at DATETIME NOT NULL DEFAULT NOW()) ENGINE=InnoDB");
		Exec(con, L"CREATE TABLE SchemaInfo (version INT NOT NULL) ENGINE=InnoDB");
		Exec(con, L"INSERT INTO SchemaInfo(version) VALUES (" + SCHEMA_VERSION.ToString() + L")");
		Exec(con, L"CREATE INDEX IX_Flight_Route ON Flight(origin_airport_id, destination_airport_id, departure_time)");
		Exec(con, L"CREATE INDEX IX_Seat_Flight ON Seat(flight_id, seat_status)");
	}

	static void AddParam(OdbcCommand^ cmd, String^ name, OdbcType type, int size) {
		cmd->Parameters->Add(name, type, size);
	}

	static void EnsurePlanSchema(OdbcConnection^ con) {
		if (!TableExists(con, L"Insurance")) {
			Exec(con,
				L"CREATE TABLE Insurance ("
				L"insurance_id INT AUTO_INCREMENT PRIMARY KEY, reservation_id INT NOT NULL UNIQUE, plan_name VARCHAR(60) NOT NULL, "
				L"premium DECIMAL(10,2) NOT NULL, status VARCHAR(20) NOT NULL, "
				L"CONSTRAINT FK_Ins_Res FOREIGN KEY (reservation_id) REFERENCES Reservation(reservation_id)) ENGINE=InnoDB");
		}
		Exec(con, L"UPDATE Seat SET seat_class = N'VIP' WHERE seat_class = N'Business' AND LEFT(seat_number, 1) = '1'");
		Exec(con, L"UPDATE Seat SET seat_class = N'Preferred' WHERE seat_class = N'Business' AND LEFT(seat_number, 1) = '2'");
	}

	static void ResetDemoPassword(OdbcConnection^ con, String^ email) {
		String^ salt = nullptr;
		String^ hash = nullptr;
		MakeHash(L"AeroEase123", salt, hash);
		OdbcCommand^ cmd = gcnew OdbcCommand(
			L"UPDATE Customer SET password_hash = @hash, password_salt = @salt, status = N'Active' "
			L"WHERE LOWER(TRIM(email)) = @email", con);
		cmd->Parameters->Add(L"@hash", OdbcType::VarChar, 128)->Value = hash;
		cmd->Parameters->Add(L"@salt", OdbcType::VarChar, 64)->Value = salt;
		cmd->Parameters->Add(L"@email", OdbcType::VarChar, 120)->Value = email->Trim()->ToLowerInvariant();
		ExecCmd(cmd);
	}

	static void EnsureDemoCustomer(OdbcConnection^ con, String^ fullName, String^ email, String^ phone) {
		String^ key = email->Trim()->ToLowerInvariant();
		OdbcCommand^ check = gcnew OdbcCommand(L"SELECT COUNT(1) FROM Customer WHERE LOWER(TRIM(email)) = @email", con);
		check->Parameters->Add(L"@email", OdbcType::VarChar, 120)->Value = key;
		if (Convert::ToInt32(ScalarCmd(check)) > 0) {
			ResetDemoPassword(con, key);
			return;
		}
		String^ salt = nullptr;
		String^ hash = nullptr;
		MakeHash(L"AeroEase123", salt, hash);
		OdbcCommand^ cmd = gcnew OdbcCommand(
			L"INSERT INTO Customer (full_name, email, phone, password_hash, password_salt, status) "
			L"VALUES (@name, @email, @phone, @hash, @salt, N'Active')", con);
		cmd->Parameters->Add(L"@name", OdbcType::NVarChar, 120)->Value = fullName;
		cmd->Parameters->Add(L"@email", OdbcType::VarChar, 120)->Value = key;
		cmd->Parameters->Add(L"@phone", OdbcType::VarChar, 30)->Value = phone;
		cmd->Parameters->Add(L"@hash", OdbcType::VarChar, 128)->Value = hash;
		cmd->Parameters->Add(L"@salt", OdbcType::VarChar, 64)->Value = salt;
		ExecCmd(cmd);
		Database::Audit(email, L"SEED_ACCOUNT", L"Customer", email, L"Demo passenger account ensured.");
	}

	static void Seed(OdbcConnection^ con) {
		OdbcTransaction^ tx = con->BeginTransaction();
		try {
			array<String^>^ codes = gcnew array<String^>{ L"MNL", L"CRK", L"CEB", L"MPH", L"ENI", L"USU", L"TAG", L"IAO", L"LGP", L"BSO", L"LAO", L"TUG", L"PPS", L"ZAM", L"DGT" };
			array<String^>^ names = gcnew array<String^>{
				L"Ninoy Aquino International", L"Clark International", L"Mactan-Cebu International",
				L"Godofredo P. Ramos (Caticlan)", L"El Nido Airport", L"Francisco B. Reyes (Busuanga)",
				L"Tagbilaran Airport", L"Sayak Airport", L"Legazpi Airport", L"Basco Airport",
				L"Laoag International", L"Tuguegarao Airport", L"Puerto Princesa International",
				L"Zamboanga International", L"Sibulan Airport"
			};
			array<String^>^ cities = gcnew array<String^>{
				L"Manila", L"Clark", L"Cebu", L"Boracay", L"El Nido", L"Coron", L"Tagbilaran",
				L"Siargao", L"Legazpi", L"Basco", L"Laoag", L"Tuguegarao", L"Puerto Princesa",
				L"Zamboanga", L"Dumaguete"
			};
			OdbcCommand^ airport = gcnew OdbcCommand(
				L"INSERT INTO Airport (airport_code, airport_name, city, country) VALUES (@c, @n, @city, N'Philippines')", con, tx);
			AddParam(airport, L"@c", OdbcType::VarChar, 3);
			AddParam(airport, L"@n", OdbcType::NVarChar, 120);
			AddParam(airport, L"@city", OdbcType::NVarChar, 80);
			for (int i = 0; i < codes->Length; i++) {
				airport->Parameters[L"@c"]->Value = codes[i];
				airport->Parameters[L"@n"]->Value = names[i];
				airport->Parameters[L"@city"]->Value = cities[i];
				ExecCmd(airport);
			}

			OdbcCommand^ craft = gcnew OdbcCommand(
				L"INSERT INTO Aircraft (registration_no, model, seat_capacity) VALUES (@r, @m, @s)", con, tx);
			AddParam(craft, L"@r", OdbcType::VarChar, 20);
			AddParam(craft, L"@m", OdbcType::NVarChar, 50);
			craft->Parameters->Add(L"@s", OdbcType::Int);
			array<String^>^ regs = gcnew array<String^>{ L"RP-C3201", L"RP-C3208", L"RP-C7201", L"RP-C7204" };
			array<String^>^ models = gcnew array<String^>{ L"Airbus A320", L"Airbus A320", L"ATR 72-600", L"ATR 72-600" };
			array<int>^ caps = gcnew array<int>{ 180, 180, 78, 78 };
			array<int>^ craftIds = gcnew array<int>(4);
			for (int i = 0; i < 4; i++) {
				craft->Parameters[L"@r"]->Value = regs[i];
				craft->Parameters[L"@m"]->Value = models[i];
				craft->Parameters[L"@s"]->Value = caps[i];
				ExecCmd(craft);
			}
			OdbcCommand^ idCmd = gcnew OdbcCommand(L"SELECT aircraft_id, registration_no FROM Aircraft", con, tx);
			OdbcDataReader^ idReader = ReadCmd(idCmd);
			Dictionary<String^, int>^ craftMap = gcnew Dictionary<String^, int>();
			while (idReader->Read()) craftMap[AsText(idReader, 1)] = AsInt(idReader, 0);
			idReader->Close();

			OdbcCommand^ dest = gcnew OdbcCommand(
				L"INSERT INTO Destination (title, region, airport_code, from_code, blurb, image_file, sort_order) "
				L"VALUES (@t, @r, @a, @f, @b, @i, @s)", con, tx);
			AddParam(dest, L"@t", OdbcType::NVarChar, 80);
			AddParam(dest, L"@r", OdbcType::NVarChar, 80);
			AddParam(dest, L"@a", OdbcType::VarChar, 3);
			AddParam(dest, L"@f", OdbcType::VarChar, 3);
			AddParam(dest, L"@b", OdbcType::NVarChar, 300);
			AddParam(dest, L"@i", OdbcType::NVarChar, 120);
			dest->Parameters->Add(L"@s", OdbcType::Int);
			array<String^>^ titles = gcnew array<String^>{
				L"Big Lagoon, El Nido", L"Nacpan Beach", L"Boracay", L"Coron", L"Chocolate Hills",
				L"Siargao", L"Mayon Volcano", L"Batanes", L"Vigan", L"Banaue Rice Terraces",
				L"Intramuros", L"Taal Volcano", L"Kawasan Falls",
				L"Zamboanga Vinta", L"Danjugan Island", L"Hundred Islands", L"Fortune Island",
				L"Blue Soil Hills", L"Callao Cave", L"Bangui Wind Farm"
			};
			array<String^>^ regions = gcnew array<String^>{
				L"Palawan", L"Palawan", L"Aklan", L"Palawan", L"Bohol", L"Surigao del Norte",
				L"Albay", L"Batanes", L"Ilocos Sur", L"Ifugao", L"Manila", L"Batangas", L"Cebu",
				L"Zamboanga del Sur", L"Negros Occidental", L"Pangasinan", L"Batangas",
				L"Mountain Province", L"Cagayan", L"Ilocos Norte"
			};
			array<String^>^ toCodes = gcnew array<String^>{
				L"ENI", L"ENI", L"MPH", L"USU", L"TAG", L"IAO", L"LGP", L"BSO", L"LAO", L"TUG", L"MNL", L"CRK", L"CEB",
				L"ZAM", L"DGT", L"CRK", L"CRK", L"TUG", L"TUG", L"LAO"
			};
			array<String^>^ fromCodes = gcnew array<String^>{
				L"MNL", L"MNL", L"MNL", L"MNL", L"MNL", L"MNL", L"MNL", L"MNL", L"MNL", L"MNL", L"CEB", L"MNL", L"MNL",
				L"MNL", L"MNL", L"MNL", L"MNL", L"MNL", L"MNL", L"MNL"
			};
			array<String^>^ blurbs = gcnew array<String^>{
				L"Limestone walls around the clear water of Bacuit Bay.",
				L"A long white beach on the road into El Nido.",
				L"White Beach, outrigger boats, and late afternoon light.",
				L"Lagoons held in by sharp green cliffs.",
				L"Grass-covered domes inland from Tagbilaran.",
				L"The Pacific boardwalk at Cloud 9.",
				L"The cone above Legazpi, seen from the Cagsawa ruins.",
				L"Wind, stone houses, and hills at the northern edge.",
				L"Calle Crisologo, a short ride from Laoag.",
				L"Stone-walled steps in the mountains beyond Tuguegarao.",
				L"The old walled city beside the Pasig and Manila Bay.",
				L"The volcano in the lake, within reach of Clark.",
				L"Tiered turquoise pools in the hills of Badian.",
				L"Colorful vintas crossing the Sulu Sea at the breakwater.",
				L"Turquoise coves and forested islets south of Dumaguete.",
				L"White-sand islets and the pilgrimage view over Lingayen Gulf.",
				L"Greek-style ruins on a cliff above the open sea.",
				L"Turquoise mineral soil on the slopes near Sagada.",
				L"A sunbeam through the cavern in the Sierra Madre.",
				L"Wind turbines in a row along the Ilocos coast."
			};
			array<String^>^ images = gcnew array<String^>{
				L"elnido-lagoon.jpg", L"nacpan.jpg", L"boracay.png", L"coron.png", L"chocolate-hills.jpg",
				L"siargao.png", L"mayon.jpg", L"batanes.png", L"vigan.png", L"banaue.jpg",
				L"intramuros.jpg", L"taal.jpg", L"kawasan.png",
				L"zamboanga.jpg", L"negros-island.jpg", L"pangasinan.jpg", L"fortune-island.jpg",
				L"sagada.jpg", L"cagayan.jpg", L"bangui.jpg"
			};
			for (int i = 0; i < titles->Length; i++) {
				dest->Parameters[L"@t"]->Value = titles[i];
				dest->Parameters[L"@r"]->Value = regions[i];
				dest->Parameters[L"@a"]->Value = toCodes[i];
				dest->Parameters[L"@f"]->Value = fromCodes[i];
				dest->Parameters[L"@b"]->Value = blurbs[i];
				dest->Parameters[L"@i"]->Value = images[i];
				dest->Parameters[L"@s"]->Value = i + 1;
				ExecCmd(dest);
			}

			Dictionary<String^, int>^ airportIds = gcnew Dictionary<String^, int>();
			OdbcCommand^ loadAirports = gcnew OdbcCommand(L"SELECT airport_id, airport_code FROM Airport", con, tx);
			OdbcDataReader^ airports = ReadCmd(loadAirports);
			while (airports->Read()) airportIds[AsText(airports, 1)] = AsInt(airports, 0);
			airports->Close();

			array<String^>^ origin = gcnew array<String^>{
				L"MNL", L"MNL", L"MNL", L"MNL", L"MNL", L"MNL", L"MNL", L"MNL", L"MNL", L"MNL", L"MNL", L"MNL", L"CEB", L"CEB", L"MNL", L"MNL"
			};
			array<String^>^ bound = gcnew array<String^>{
				L"MPH", L"ENI", L"USU", L"TAG", L"IAO", L"LGP", L"BSO", L"LAO", L"TUG", L"PPS", L"CEB", L"CRK", L"TAG", L"IAO", L"ZAM", L"DGT"
			};
			array<int>^ minutes = gcnew array<int>{ 55, 80, 75, 90, 105, 70, 95, 60, 70, 80, 80, 40, 35, 55, 105, 75 };
			array<int>^ fares = gcnew array<int>{ 2890, 5450, 4980, 3250, 4680, 2740, 6120, 3120, 3380, 4190, 2590, 1890, 1790, 2890, 4680, 3520 };

			OdbcCommand^ flight = gcnew OdbcCommand(
				L"INSERT INTO Flight (flight_number, departure_time, arrival_time, base_fare, status, aircraft_id, origin_airport_id, destination_airport_id) "
				L"VALUES (@no, @dep, @arr, @fare, N'Scheduled', @ac, @o, @d); SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx);
			AddParam(flight, L"@no", OdbcType::VarChar, 10);
			flight->Parameters->Add(L"@dep", OdbcType::DateTime);
			flight->Parameters->Add(L"@arr", OdbcType::DateTime);
			OdbcParameter^ fareParam = flight->Parameters->Add(L"@fare", OdbcType::Decimal);
			fareParam->Precision = 10;
			fareParam->Scale = 2;
			flight->Parameters->Add(L"@ac", OdbcType::Int);
			flight->Parameters->Add(L"@o", OdbcType::Int);
			flight->Parameters->Add(L"@d", OdbcType::Int);

			DataTable^ seats = gcnew DataTable();
			seats->Columns->Add(L"seat_number", String::typeid);
			seats->Columns->Add(L"seat_class", String::typeid);
			seats->Columns->Add(L"seat_status", String::typeid);
			seats->Columns->Add(L"flight_id", int::typeid);
			array<String^>^ letters = gcnew array<String^>{ L"A", L"B", L"C", L"D", L"E", L"F" };
			int serial = 1000;
			DateTime today = DateTime::Today;

			for (int day = 1; day <= 5; day++) {
				for (int bank = 0; bank < 2; bank++) {
					int hour = bank == 0 ? 8 : 15;
					int minute = bank == 0 ? 20 : 40;
					for (int route = 0; route < origin->Length; route++) {
						for (int direction = 0; direction < 2; direction++) {
							String^ from = direction == 0 ? origin[route] : bound[route];
							String^ to = direction == 0 ? bound[route] : origin[route];
							bool island = to == L"ENI" || from == L"ENI" || to == L"USU" || from == L"USU"
								|| to == L"IAO" || from == L"IAO" || to == L"BSO" || from == L"BSO"
								|| to == L"TAG" || from == L"TAG";
							String^ reg = island ? regs[2 + (serial % 2)] : regs[serial % 2];
							DateTime depart = today.AddDays(day).AddHours(hour).AddMinutes(minute + (direction == 1 ? 15 : 0));
							DateTime arrive = depart.AddMinutes(minutes[route]);
							flight->Parameters[L"@no"]->Value = L"AE" + serial.ToString();
							flight->Parameters[L"@dep"]->Value = depart;
							flight->Parameters[L"@arr"]->Value = arrive;
							flight->Parameters[L"@fare"]->Value = Decimal(fares[route]);
							flight->Parameters[L"@ac"]->Value = craftMap[reg];
							flight->Parameters[L"@o"]->Value = airportIds[from];
							flight->Parameters[L"@d"]->Value = airportIds[to];
							int flightId = ExecuteInsert(flight);
							for (int row = 1; row <= 5; row++) {
								String^ cabin = row == 1 ? L"VIP" : (row == 2 ? L"Preferred" : L"Economy");
								for (int col = 0; col < letters->Length; col++) {
									DataRow^ seat = seats->NewRow();
									seat[L"seat_number"] = row.ToString() + letters[col];
									seat[L"seat_class"] = cabin;
									seat[L"seat_status"] = L"Available";
									seat[L"flight_id"] = flightId;
									seats->Rows->Add(seat);
								}
							}
							serial++;
						}
					}
				}
			}

			for (int start = 0; start < seats->Rows->Count; start += 150) {
				StringBuilder^ batch = gcnew StringBuilder();
				batch->Append(L"INSERT INTO Seat (seat_number, seat_class, seat_status, flight_id) VALUES ");
				int end = Math::Min(start + 150, seats->Rows->Count);
				for (int i = start; i < end; i++) {
					if (i > start) batch->Append(L",");
					DataRow^ row = seats->Rows[i];
					batch->AppendFormat(L"('{0}','{1}','{2}',{3})",
						Convert::ToString(row[L"seat_number"]),
						Convert::ToString(row[L"seat_class"]),
						Convert::ToString(row[L"seat_status"]),
						Convert::ToInt32(row[L"flight_id"]));
				}
				ExecTx(con, tx, batch->ToString());
			}

			String^ salt = nullptr;
			String^ hash = nullptr;
			MakeHash(L"AeroEase123", salt, hash);
			OdbcCommand^ customer = gcnew OdbcCommand(
				L"INSERT INTO Customer (full_name, email, phone, password_hash, password_salt, status) "
				L"VALUES (N'Juan dela Cruz', @email, @phone, @hash, @salt, N'Active'); SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx);
			customer->Parameters->Add(L"@email", OdbcType::VarChar, 120)->Value = L"juan@aeroease.ph";
			customer->Parameters->Add(L"@phone", OdbcType::VarChar, 30)->Value = L"09171234567";
			customer->Parameters->Add(L"@hash", OdbcType::VarChar, 128)->Value = hash;
			customer->Parameters->Add(L"@salt", OdbcType::VarChar, 64)->Value = salt;
			int customerId = ExecuteInsert(customer);

			String^ witchSalt = nullptr;
			String^ witchHash = nullptr;
			MakeHash(L"AeroEase123", witchSalt, witchHash);
			OdbcCommand^ witch = gcnew OdbcCommand(
				L"INSERT INTO Customer (full_name, email, phone, password_hash, password_salt, status) "
				L"VALUES (N'Witch Santos', @email, @phone, @hash, @salt, N'Active')", con, tx);
			witch->Parameters->Add(L"@email", OdbcType::VarChar, 120)->Value = L"witch@aeroease.ph";
			witch->Parameters->Add(L"@phone", OdbcType::VarChar, 30)->Value = L"09189876543";
			witch->Parameters->Add(L"@hash", OdbcType::VarChar, 128)->Value = witchHash;
			witch->Parameters->Add(L"@salt", OdbcType::VarChar, 64)->Value = witchSalt;
			ExecCmd(witch);

			String^ adminSalt = nullptr;
			String^ adminHash = nullptr;
			MakeHash(L"AeroEase123", adminSalt, adminHash);
			OdbcCommand^ admin = gcnew OdbcCommand(
				L"INSERT INTO Admin (full_name, email, password_hash, password_salt, role) "
				L"VALUES (N'AeroEase Desk', @email, @hash, @salt, N'Supervisor')", con, tx);
			admin->Parameters->Add(L"@email", OdbcType::VarChar, 120)->Value = L"desk@aeroease.ph";
			admin->Parameters->Add(L"@hash", OdbcType::VarChar, 128)->Value = adminHash;
			admin->Parameters->Add(L"@salt", OdbcType::VarChar, 64)->Value = adminSalt;
			ExecCmd(admin);

			OdbcCommand^ sample = gcnew OdbcCommand(
				L"SELECT f.flight_id, s.seat_id, f.base_fare, f.departure_time "
				L"FROM Flight f "
				L"JOIN Airport o ON o.airport_id = f.origin_airport_id AND o.airport_code = 'MNL' "
				L"JOIN Airport d ON d.airport_id = f.destination_airport_id AND d.airport_code = 'MPH' "
				L"JOIN Seat s ON s.flight_id = f.flight_id AND s.seat_number = '4A' "
				L"WHERE f.departure_time > GETDATE() ORDER BY f.departure_time LIMIT 1", con, tx);
			OdbcDataReader^ sampleRow = ReadCmd(sample);
			if (sampleRow->Read()) {
				int flightId = AsInt(sampleRow, 0);
				int seatId = AsInt(sampleRow, 1);
				Decimal base = Convert::ToDecimal(sampleRow->GetValue(2));
				sampleRow->Close();
				String^ quoteError = nullptr;
				FareQuote^ quote = Database::Quote(base, L"Economy", L"", false, quoteError);
				OdbcCommand^ reserve = gcnew OdbcCommand(
					L"INSERT INTO Reservation (pnr_code, booking_date, reservation_status, total_amount, base_fare, taxes, fees, discount, promo_code, customer_id, seat_id, flight_id) "
					L"VALUES (N'JL9K2Q', GETDATE(), N'Confirmed', @total, @base, @tax, @fee, @off, NULL, @cid, @seat, @flight); "
					L"SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx);
				OdbcParameter^ pTotal = reserve->Parameters->Add(L"@total", OdbcType::Decimal); pTotal->Precision = 12; pTotal->Scale = 2; pTotal->Value = quote->Total;
				OdbcParameter^ pBase = reserve->Parameters->Add(L"@base", OdbcType::Decimal); pBase->Precision = 12; pBase->Scale = 2; pBase->Value = quote->Base;
				OdbcParameter^ pTax = reserve->Parameters->Add(L"@tax", OdbcType::Decimal); pTax->Precision = 12; pTax->Scale = 2; pTax->Value = quote->Taxes;
				OdbcParameter^ pFee = reserve->Parameters->Add(L"@fee", OdbcType::Decimal); pFee->Precision = 12; pFee->Scale = 2; pFee->Value = quote->Fees;
				OdbcParameter^ pOff = reserve->Parameters->Add(L"@off", OdbcType::Decimal); pOff->Precision = 12; pOff->Scale = 2; pOff->Value = quote->Discount;
				reserve->Parameters->Add(L"@cid", OdbcType::Int)->Value = customerId;
				reserve->Parameters->Add(L"@seat", OdbcType::Int)->Value = seatId;
				reserve->Parameters->Add(L"@flight", OdbcType::Int)->Value = flightId;
				int reservationId = ExecuteInsert(reserve);

				OdbcCommand^ person = gcnew OdbcCommand(
					L"INSERT INTO Passenger (first_name, last_name, date_of_birth, nationality, gender, reservation_id) "
					L"VALUES (N'Juan', N'dela Cruz', @dob, N'Filipino', N'Male', @rid); SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx);
				person->Parameters->Add(L"@dob", OdbcType::Date)->Value = DateTime(1998, 4, 12);
				person->Parameters->Add(L"@rid", OdbcType::Int)->Value = reservationId;
				int passengerId = ExecuteInsert(person);

				OdbcCommand^ document = gcnew OdbcCommand(
					L"INSERT INTO TravelDocument (document_type, document_number, verification_status, uploaded_at, passenger_id) "
					L"VALUES (N'Passport', N'P1234567', N'Verified', GETDATE(), @pid)", con, tx);
				document->Parameters->Add(L"@pid", OdbcType::Int)->Value = passengerId;
				ExecCmd(document);

				OdbcCommand^ payment = gcnew OdbcCommand(
					L"INSERT INTO Payment (payment_reference, amount, payment_method, payment_status, paid_at, reservation_id) "
					L"VALUES (N'PAY-4567', @amt, N'GCash', N'Paid', GETDATE(), @rid); SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx);
				OdbcParameter^ pAmt = payment->Parameters->Add(L"@amt", OdbcType::Decimal); pAmt->Precision = 12; pAmt->Scale = 2; pAmt->Value = quote->Total;
				payment->Parameters->Add(L"@rid", OdbcType::Int)->Value = reservationId;
				int paymentId = ExecuteInsert(payment);

				OdbcCommand^ ticket = gcnew OdbcCommand(
					L"INSERT INTO Ticket (ticket_number, issued_at, ticket_status, reservation_id) "
					L"VALUES (N'8094412901821', GETDATE(), N'Issued', @rid)", con, tx);
				ticket->Parameters->Add(L"@rid", OdbcType::Int)->Value = reservationId;
				ExecCmd(ticket);

				OdbcCommand^ receipt = gcnew OdbcCommand(
					L"INSERT INTO Receipt (receipt_number, payment_id, reservation_id, amount, status, issued_at) "
					L"VALUES (N'OR-DEMO-1001', @pid, @rid, @amt, N'Issued', GETDATE())", con, tx);
				receipt->Parameters->Add(L"@pid", OdbcType::Int)->Value = paymentId;
				receipt->Parameters->Add(L"@rid", OdbcType::Int)->Value = reservationId;
				OdbcParameter^ rAmt = receipt->Parameters->Add(L"@amt", OdbcType::Decimal); rAmt->Precision = 12; rAmt->Scale = 2; rAmt->Value = quote->Total;
				ExecCmd(receipt);

				OdbcCommand^ hold = gcnew OdbcCommand(
					L"UPDATE Seat SET seat_status = N'Booked', locked_by = NULL, locked_at = NULL WHERE seat_id = @id", con, tx);
				hold->Parameters->Add(L"@id", OdbcType::Int)->Value = seatId;
				ExecCmd(hold);

				OdbcCommand^ mail = gcnew OdbcCommand(
					L"INSERT INTO EmailLog (recipient, subject, body, sent_at, reservation_id) "
					L"VALUES (@to, N'Your AeroEase booking JL9K2Q', N'Juan, your seat 4A to Boracay is confirmed. Present e-ticket 8094412901821 at the airport.', GETDATE(), @rid)", con, tx);
				mail->Parameters->Add(L"@to", OdbcType::VarChar, 120)->Value = L"juan@aeroease.ph";
				mail->Parameters->Add(L"@rid", OdbcType::Int)->Value = reservationId;
				ExecCmd(mail);
			}
			else {
				sampleRow->Close();
			}

			OdbcCommand^ audit = gcnew OdbcCommand(
				L"INSERT INTO AuditLog (actor, action, entity_name, entity_id, details, created_at) "
				L"VALUES (N'system', N'SEED', N'Database', N'1', N'Philippine timetable and demo passenger were created.', GETDATE())", con, tx);
			ExecCmd(audit);
			tx->Commit();
		}
		catch (Exception^) {
			try { tx->Rollback(); }
			catch (Exception^) {}
			throw;
		}
	}

	void Database::Initialize() {
		EnsureLocalDb();
		EnsureCreated();
		bool rebuild = false;
		{
			ConnGuard guard(false);
			bool exists = TableExists(guard.Get(), L"SchemaInfo");
			if (exists) {
				Object^ version = Scalar(guard.Get(), L"SELECT version FROM SchemaInfo LIMIT 1");
				Object^ column = Scalar(guard.Get(), L"SELECT COUNT(*) FROM information_schema.columns WHERE table_schema = DATABASE() AND LOWER(table_name) = 'seat' AND LOWER(column_name) = 'locked_by'");
				int number = version == nullptr || version == DBNull::Value ? 0 : Convert::ToInt32(version);
				int locked = column == nullptr || column == DBNull::Value ? 0 : Convert::ToInt32(column);
				if (locked > 0 && number > 0 && number < SCHEMA_VERSION) {
					OdbcCommand^ bump = gcnew OdbcCommand(L"UPDATE SchemaInfo SET version = @v", guard.Get());
					bump->Parameters->Add(L"@v", OdbcType::Int)->Value = SCHEMA_VERSION;
					ExecCmd(bump);
					rebuild = false;
				}
				else rebuild = number != SCHEMA_VERSION || locked == 0;
			}
		}
		if (rebuild) DropDatabase();
		{
			ConnGuard guard(false);
			if (!TableExists(guard.Get(), L"SchemaInfo")) CreateSchema(guard.Get());
			Exec(guard.Get(),
				L"UPDATE Seat SET seat_status = N'Available', locked_by = NULL, locked_at = NULL "
				L"WHERE seat_status = N'Locked' AND locked_at < DATEADD(minute, -20, GETDATE())");
			Exec(guard.Get(),
				L"UPDATE Destination SET image_file = N'bangui.jpg' WHERE image_file = N'bangui.webp'");
			Object^ count = Scalar(guard.Get(), L"SELECT COUNT(1) FROM Airport");
			if (Convert::ToInt32(count) == 0) Seed(guard.Get());
			EnsurePlanSchema(guard.Get());
			EnsureDemoCustomer(guard.Get(), L"Juan dela Cruz", L"juan@aeroease.ph", L"09171234567");
			EnsureDemoCustomer(guard.Get(), L"Witch Santos", L"witch@aeroease.ph", L"09189876543");
		}
	}

	String^ Database::CabinLabel(String^ cabin) {
		if (cabin == nullptr) return L"Economy";
		if (cabin == L"VIP" || cabin == L"Business") return L"VIP / High Class";
		if (cabin == L"Preferred") return L"Preferred / Extra Legroom";
		return L"Economy";
	}

	String^ Database::CabinPerks(String^ cabin) {
		if (cabin == L"VIP" || cabin == L"Business")
			return L"Priority boarding · complimentary checked bag · lounge access";
		if (cabin == L"Preferred")
			return L"Extra legroom · priority boarding · preferred seat location";
		return L"Standard seat · carry-on included";
	}

	String^ Database::StatusLine() {
		ConnGuard guard(false);
		int airports = Convert::ToInt32(Scalar(guard.Get(), L"SELECT COUNT(1) FROM Airport"));
		int flights = Convert::ToInt32(Scalar(guard.Get(), L"SELECT COUNT(1) FROM Flight"));
		int seats = Convert::ToInt32(Scalar(guard.Get(), L"SELECT COUNT(1) FROM Seat"));
		return L"MariaDB aeroease_passenger  ·  airports=" + airports.ToString() + L" flights=" + flights.ToString() + L" seats=" + seats.ToString();
	}

	bool Database::Register(String^ fullName, String^ email, String^ phone, String^ password, String^% error) {
		error = nullptr;
		String^ salt = nullptr;
		String^ hash = nullptr;
		MakeHash(password, salt, hash);
		try {
			ConnGuard guard(false);
			OdbcCommand^ cmd = gcnew OdbcCommand(
				L"INSERT INTO Customer (full_name, email, phone, password_hash, password_salt, status) "
				L"VALUES (@name, @email, @phone, @hash, @salt, N'Active')", guard.Get());
			cmd->Parameters->Add(L"@name", OdbcType::NVarChar, 120)->Value = fullName->Trim();
			cmd->Parameters->Add(L"@email", OdbcType::VarChar, 120)->Value = email->Trim()->ToLowerInvariant();
			cmd->Parameters->Add(L"@phone", OdbcType::VarChar, 30)->Value = phone->Trim();
			cmd->Parameters->Add(L"@hash", OdbcType::VarChar, 128)->Value = hash;
			cmd->Parameters->Add(L"@salt", OdbcType::VarChar, 64)->Value = salt;
			ExecCmd(cmd);
			Audit(email, L"REGISTER", L"Customer", email, L"New passenger account.");
			return true;
		}
		catch (OdbcException^ ex) {
			String^ message = ex->Message == nullptr ? L"" : ex->Message;
			if (message->IndexOf(L"Duplicate", StringComparison::OrdinalIgnoreCase) >= 0) error = L"An account with that email already exists.";
			else error = Friendly(ex);
			return false;
		}
	}

	Session^ Database::Login(String^ email, String^ password, String^% error) {
		error = nullptr;
		ConnGuard guard(false);
		String^ key = email->Trim()->ToLowerInvariant();
		OdbcCommand^ cmd = gcnew OdbcCommand(
			L"SELECT customer_id, full_name, email, phone, password_hash, password_salt, status FROM Customer "
			L"WHERE LOWER(TRIM(email)) = @email", guard.Get());
		cmd->Parameters->Add(L"@email", OdbcType::VarChar, 120)->Value = key;
		OdbcDataReader^ rd = ReadCmd(cmd);
		if (!rd->Read()) {
			rd->Close();
			error = L"Email or password is incorrect.";
			return nullptr;
		}
		String^ status = AsText(rd, 6);
		String^ hash = AsText(rd, 4);
		String^ salt = AsText(rd, 5);
		Session^ session = gcnew Session();
		session->CustomerId = AsInt(rd, 0);
		session->FullName = AsText(rd, 1);
		session->Email = AsText(rd, 2);
		session->Phone = AsText(rd, 3);
		rd->Close();
		bool active = String::Equals(status, L"Active", StringComparison::OrdinalIgnoreCase);
		if (!active || !CheckHash(password, salt, hash)) {
			error = L"Email or password is incorrect.";
			return nullptr;
		}
		Audit(session->Email, L"LOGIN", L"Customer", session->CustomerId.ToString(), L"Signed in.");
		return session;
	}

	bool Database::UpdateProfile(Session^ session, String^ fullName, String^ phone, String^ newPassword, String^% error) {
		error = nullptr;
		if (fullName->Trim()->Length < 2) { error = L"Enter the name that should appear on your bookings."; return false; }
		ConnGuard guard(false);
		OdbcCommand^ cmd = gcnew OdbcCommand(
			L"UPDATE Customer SET full_name = @name, phone = @phone WHERE customer_id = @id", guard.Get());
		cmd->Parameters->Add(L"@name", OdbcType::NVarChar, 120)->Value = fullName->Trim();
		cmd->Parameters->Add(L"@phone", OdbcType::VarChar, 30)->Value = phone->Trim();
		cmd->Parameters->Add(L"@id", OdbcType::Int)->Value = session->CustomerId;
		ExecCmd(cmd);
		if (!String::IsNullOrWhiteSpace(newPassword)) {
			String^ salt = nullptr;
			String^ hash = nullptr;
			MakeHash(newPassword, salt, hash);
			OdbcCommand^ pass = gcnew OdbcCommand(
				L"UPDATE Customer SET password_hash = @hash, password_salt = @salt WHERE customer_id = @id", guard.Get());
			pass->Parameters->Add(L"@hash", OdbcType::VarChar, 128)->Value = hash;
			pass->Parameters->Add(L"@salt", OdbcType::VarChar, 64)->Value = salt;
			pass->Parameters->Add(L"@id", OdbcType::Int)->Value = session->CustomerId;
			ExecCmd(pass);
		}
		session->FullName = fullName->Trim();
		session->Phone = phone->Trim();
		Audit(session->Email, L"PROFILE_UPDATED", L"Customer", session->CustomerId.ToString(), L"Profile saved.");
		return true;
	}

	DataTable^ Database::Airports() {
		ConnGuard guard(false);
		OdbcDataAdapter^ adapter = gcnew OdbcDataAdapter(
			L"SELECT airport_code, airport_name, city FROM Airport ORDER BY city", guard.Get());
		DataTable^ table = gcnew DataTable();
		adapter->Fill(table);
		return table;
	}

	static String^ DestinationHighlights(String^ code) {
		if (String::IsNullOrWhiteSpace(code)) return L"";
		String^ c = code->Trim()->ToUpperInvariant();
		if (c == L"ENI") return L"\u2022 Big Lagoon and Small Lagoon boat tours\r\n\u2022 Nacpan Beach and Duli Beach\r\n\u2022 Taraw Cliff viewpoint in El Nido town";
		if (c == L"MPH") return L"\u2022 White Beach stations 1\u20133\r\n\u2022 Island hopping and paraw sails at golden hour\r\n\u2022 Mount Luho panoramic lookout";
		if (c == L"USU") return L"\u2022 Kayangan and Barracuda Lakes\r\n\u2022 Twin Lagoon and Siete Pecados snorkeling\r\n\u2022 Maquinit Hot Springs after a day on the water";
		if (c == L"TAG") return L"\u2022 Chocolate Hills viewing deck in Carmen\r\n\u2022 Loboc River cruise and floating restaurants\r\n\u2022 Tarsier sanctuary near Corella";
		if (c == L"IAO") return L"\u2022 Cloud 9 boardwalk and surf break\r\n\u2022 Sugba Lagoon paddle and cliff jumps\r\n\u2022 Magpupungko rock pools at low tide";
		if (c == L"LGP") return L"\u2022 Cagsawa Ruins with Mayon Volcano backdrop\r\n\u2022 Daraga Church hilltop views\r\n\u2022 ATV trails around the volcano foothills";
		if (c == L"BSO") return L"\u2022 Sabtang Island stone houses and hedgerows\r\n\u2022 Marlboro Country rolling hills\r\n\u2022 Honesty Coffee Shop in Ivana";
		if (c == L"LAO") return L"\u2022 Calle Crisologo cobblestone heritage strip\r\n\u2022 Bantay Bell Tower sunset\r\n\u2022 Baluarte and northern Ilocos countryside";
		if (c == L"TUG") return L"\u2022 Banaue Rice Terraces viewpoints\r\n\u2022 Batad village amphitheater trek\r\n\u2022 Tappiya Falls hike from Batad saddle";
		if (c == L"MNL") return L"\u2022 Intramuros walls and Fort Santiago\r\n\u2022 Rizal Park and Manila Bay sunset\r\n\u2022 National Museum and nearby Binondo food walks";
		if (c == L"CRK") return L"\u2022 Nayong Pilipino Clark heritage park\r\n\u2022 Mount Pinatubo crater day trips\r\n\u2022 Sandbox outdoor adventure zone";
		if (c == L"CEB") return L"\u2022 Kawasan Falls canyoneering in Badian\r\n\u2022 Oslob whale shark visit (regulated)\r\n\u2022 Heritage sites in downtown Cebu City";
		if (c == L"ZAM") return L"\u2022 Pink Sand Beach and Little Santa Cruz Island\r\n\u2022 Fort Pilar and vinta harbor views\r\n\u2022 Merloquet Falls side trip";
		if (c == L"DGT") return L"\u2022 Danjugan Island marine reserve\r\n\u2022 Apo Island world-class snorkeling\r\n\u2022 Silliman University and Dumaguete boulevard";
		if (c == L"PPS") return L"\u2022 Underground River UNESCO tour\r\n\u2022 Sabang Beach and mangrove paddles\r\n\u2022 Honda Bay island hopping";
		return L"\u2022 Local food and crafts near the airport town\r\n\u2022 Guided day tours with community operators\r\n\u2022 Sunsets along the nearest coastline";
	}

	static String^ DestinationHighlightsFor(String^ title, String^ code) {
		if (!String::IsNullOrWhiteSpace(title)) {
			String^ t = title->Trim();
			if (t == L"Nacpan Beach")
				return L"\u2022 Long cream sand beach with twin coves (Twin Beach)\r\n\u2022 Duli Beach and waterfalls inland from El Nido Norte\r\n\u2022 Roadside grills and tricycle hop from El Nido town";
			if (t == L"Taal Volcano")
				return L"\u2022 Boat crossing to Taal Volcano island crater\r\n\u2022 Viewpoints across Taal Lake from Tagaytay ridge\r\n\u2022 Heritage churches and coffee farms around Batangas";
			if (t == L"Hundred Islands")
				return L"\u2022 Island-hopping among 124 islets in Alaminos\r\n\u2022 Pilgrimage viewpoint and clear snorkeling coves\r\n\u2022 Lingayen Gulf beaches and Patar white sand nearby";
			if (t == L"Fortune Island")
				return L"\u2022 Greek-style pillars on the cliff at the island summit\r\n\u2022 Snorkeling drops and short trekking routes\r\n\u2022 Boat ride from Nasugbu coast (day trip from Manila/Clark)";
			if (t == L"Blue Soil Hills")
				return L"\u2022 Turquoise mineral soil hills near Sagada\r\n\u2022 Hanging Coffins and Echo Valley walks\r\n\u2022 Kiltepan sunrise viewpoint in the Cordillera";
			if (t == L"Callao Cave")
				return L"\u2022 Cathedral chamber with natural skylight beam\r\n\u2022 Chapel chamber and nine connected cave rooms\r\n\u2022 Penablanca limestone country along the Cagayan River";
			if (t == L"Bangui Wind Farm")
				return L"\u2022 Row of giant turbines along Bangui Bay\r\n\u2022 Cape Bojeador Lighthouse in Burgos\r\n\u2022 Pagudpud beaches and Patapat Viaduct day drives";
		}
		return DestinationHighlights(code);
	}

	DestinationSpot^ Database::FindDestination(String^ title, String^ toCode, String^ fromCode) {
		if (String::IsNullOrWhiteSpace(title) && String::IsNullOrWhiteSpace(toCode)) return nullptr;
		ConnGuard guard(false);
		OdbcCommand^ cmd;
		if (!String::IsNullOrWhiteSpace(title)) {
			cmd = gcnew OdbcCommand(
				L"SELECT title, region, airport_code, from_code, blurb, image_file FROM Destination "
				L"WHERE title = @title LIMIT 1", guard.Get());
			cmd->Parameters->Add(L"@title", OdbcType::NVarChar, 80)->Value = title->Trim();
		}
		else {
			String^ sql =
				L"SELECT title, region, airport_code, from_code, blurb, image_file FROM Destination WHERE airport_code = @to ";
			if (!String::IsNullOrWhiteSpace(fromCode))
				sql += L"AND from_code = @from ";
			sql += L"ORDER BY sort_order LIMIT 1";
			cmd = gcnew OdbcCommand(sql, guard.Get());
			cmd->Parameters->Add(L"@to", OdbcType::VarChar, 3)->Value = toCode->Trim()->ToUpperInvariant();
			if (!String::IsNullOrWhiteSpace(fromCode))
				cmd->Parameters->Add(L"@from", OdbcType::VarChar, 3)->Value = fromCode->Trim()->ToUpperInvariant();
		}
		OdbcDataReader^ rd = ReadCmd(cmd);
		if (!rd->Read()) {
			rd->Close();
			return nullptr;
		}
		DestinationSpot^ spot = gcnew DestinationSpot();
		spot->Title = AsText(rd, 0);
		spot->Region = AsText(rd, 1);
		spot->ToCode = AsText(rd, 2);
		spot->FromCode = AsText(rd, 3);
		spot->Blurb = AsText(rd, 4);
		spot->ImageFile = rd->IsDBNull(5) ? L"" : AsText(rd, 5);
		rd->Close();
		spot->Highlights = DestinationHighlightsFor(spot->Title, spot->ToCode);
		return spot;
	}

	DataTable^ Database::Destinations() {
		ConnGuard guard(false);
		OdbcDataAdapter^ adapter = gcnew OdbcDataAdapter(
			L"SELECT title, region, airport_code, from_code, blurb, image_file, sort_order FROM Destination ORDER BY sort_order", guard.Get());
		DataTable^ table = gcnew DataTable();
		adapter->Fill(table);
		return table;
	}

	Decimal Database::LowestFare(String^ fromCode, String^ toCode) {
		ConnGuard guard(false);
		OdbcCommand^ cmd = gcnew OdbcCommand(
			L"SELECT MIN(f.base_fare) FROM Flight f "
			L"JOIN Airport o ON o.airport_id = f.origin_airport_id "
			L"JOIN Airport d ON d.airport_id = f.destination_airport_id "
			L"WHERE o.airport_code = @from AND d.airport_code = @to AND f.departure_time >= GETDATE()", guard.Get());
		cmd->Parameters->Add(L"@from", OdbcType::VarChar, 3)->Value = fromCode;
		cmd->Parameters->Add(L"@to", OdbcType::VarChar, 3)->Value = toCode;
		Object^ value = ScalarCmd(cmd);
		if (value == nullptr || value == DBNull::Value) return Decimal(-1);
		return Convert::ToDecimal(value);
	}

	DataTable^ Database::SearchFlights(String^ fromCode, String^ toCode, DateTime day, String^ cabin, String^ sort) {
		String^ order = L"f.departure_time ASC";
		if (sort == L"Lowest fare") order = L"f.base_fare ASC";
		else if (sort == L"Highest fare") order = L"f.base_fare DESC";
		String^ sql =
			L"SELECT f.flight_id, f.flight_number, o.airport_code AS origin_code, o.city AS origin_city, "
			L"d.airport_code AS dest_code, d.city AS dest_city, f.departure_time, f.arrival_time, f.base_fare, "
			L"a.model, a.registration_no, "
			L"SUM(CASE WHEN s.seat_class = N'Economy' AND s.seat_status = N'Available' THEN 1 ELSE 0 END) AS eco_left, "
			L"SUM(CASE WHEN s.seat_class = N'Preferred' AND s.seat_status = N'Available' THEN 1 ELSE 0 END) AS pref_left, "
			L"SUM(CASE WHEN s.seat_class IN (N'VIP', N'Business') AND s.seat_status = N'Available' THEN 1 ELSE 0 END) AS vip_left "
			L"FROM Flight f "
			L"JOIN Airport o ON o.airport_id = f.origin_airport_id "
			L"JOIN Airport d ON d.airport_id = f.destination_airport_id "
			L"JOIN Aircraft a ON a.aircraft_id = f.aircraft_id "
			L"JOIN Seat s ON s.flight_id = f.flight_id "
			L"WHERE o.airport_code = @from AND d.airport_code = @to "
			L"AND f.departure_time >= @day AND f.departure_time < @next AND f.status = N'Scheduled' "
			L"GROUP BY f.flight_id, f.flight_number, o.airport_code, o.city, d.airport_code, d.city, "
			L"f.departure_time, f.arrival_time, f.base_fare, a.model, a.registration_no "
			L"HAVING (@cabin = N'Any' AND (SUM(CASE WHEN s.seat_status = N'Available' THEN 1 ELSE 0 END) > 0) "
			L"OR (@cabin = N'Economy' AND SUM(CASE WHEN s.seat_class = N'Economy' AND s.seat_status = N'Available' THEN 1 ELSE 0 END) > 0) "
			L"OR (@cabin = N'Preferred' AND SUM(CASE WHEN s.seat_class = N'Preferred' AND s.seat_status = N'Available' THEN 1 ELSE 0 END) > 0) "
			L"OR (@cabin = N'VIP' AND SUM(CASE WHEN s.seat_class IN (N'VIP', N'Business') AND s.seat_status = N'Available' THEN 1 ELSE 0 END) > 0)) "
			L"ORDER BY " + order;
		ConnGuard guard(false);
		OdbcCommand^ cmd = gcnew OdbcCommand(sql, guard.Get());
		cmd->Parameters->Add(L"@from", OdbcType::VarChar, 3)->Value = fromCode;
		cmd->Parameters->Add(L"@to", OdbcType::VarChar, 3)->Value = toCode;
		cmd->Parameters->Add(L"@day", OdbcType::DateTime)->Value = day.Date;
		cmd->Parameters->Add(L"@next", OdbcType::DateTime)->Value = day.Date.AddDays(1);
		cmd->Parameters->Add(L"@cabin", OdbcType::NVarChar, 20)->Value = cabin;
		OdbcDataAdapter^ adapter = Adapt(cmd);
		DataTable^ table = gcnew DataTable();
		adapter->Fill(table);
		return table;
	}

	FlightView^ Database::LoadFlight(int flightId) {
		ConnGuard guard(false);
		OdbcCommand^ cmd = gcnew OdbcCommand(
			L"SELECT f.flight_id, f.flight_number, f.departure_time, f.arrival_time, f.base_fare, f.status, "
			L"o.airport_code, o.city, o.airport_name, d.airport_code, d.city, d.airport_name, a.model, a.registration_no, "
			L"SUM(CASE WHEN s.seat_class = N'Economy' AND s.seat_status = N'Available' THEN 1 ELSE 0 END) AS eco_left, "
			L"SUM(CASE WHEN s.seat_class = N'Preferred' AND s.seat_status = N'Available' THEN 1 ELSE 0 END) AS pref_left, "
			L"SUM(CASE WHEN s.seat_class IN (N'VIP', N'Business') AND s.seat_status = N'Available' THEN 1 ELSE 0 END) AS vip_left "
			L"FROM Flight f "
			L"JOIN Airport o ON o.airport_id = f.origin_airport_id "
			L"JOIN Airport d ON d.airport_id = f.destination_airport_id "
			L"JOIN Aircraft a ON a.aircraft_id = f.aircraft_id "
			L"JOIN Seat s ON s.flight_id = f.flight_id "
			L"WHERE f.flight_id = @id "
			L"GROUP BY f.flight_id, f.flight_number, f.departure_time, f.arrival_time, f.base_fare, f.status, "
			L"o.airport_code, o.city, o.airport_name, d.airport_code, d.city, d.airport_name, a.model, a.registration_no", guard.Get());
		cmd->Parameters->Add(L"@id", OdbcType::Int)->Value = flightId;
		OdbcDataReader^ rd = ReadCmd(cmd);
		if (!rd->Read()) { rd->Close(); return nullptr; }
		FlightView^ flight = gcnew FlightView();
		flight->FlightId = AsInt(rd, 0);
		flight->FlightNumber = AsText(rd, 1);
		flight->Depart = AsWhen(rd, 2);
		flight->Arrive = AsWhen(rd, 3);
		flight->BaseFare = AsMoney(rd, 4);
		flight->Status = AsText(rd, 5);
		flight->OriginCode = AsText(rd, 6);
		flight->OriginCity = AsText(rd, 7);
		flight->OriginName = AsText(rd, 8);
		flight->DestCode = AsText(rd, 9);
		flight->DestCity = AsText(rd, 10);
		flight->DestName = AsText(rd, 11);
		flight->Aircraft = AsText(rd, 12);
		flight->Registration = AsText(rd, 13);
		flight->EcoLeft = AsInt(rd, 14);
		flight->PrefLeft = AsInt(rd, 15);
		flight->VipLeft = AsInt(rd, 16);
		rd->Close();
		OdbcCommand^ story = gcnew OdbcCommand(
			L"SELECT title, blurb, image_file FROM Destination WHERE airport_code = @code ORDER BY sort_order LIMIT 1", guard.Get());
		story->Parameters->Add(L"@code", OdbcType::VarChar, 3)->Value = flight->DestCode;
		OdbcDataReader^ storyRow = ReadCmd(story);
		if (storyRow->Read()) {
			flight->Title = AsText(storyRow, 0);
			flight->Blurb = AsText(storyRow, 1);
			flight->ImageFile = storyRow->IsDBNull(2) ? L"" : AsText(storyRow, 2);
		}
		else {
			flight->Title = flight->DestCity;
			flight->Blurb = L"A scheduled AeroEase service.";
			flight->ImageFile = L"";
		}
		storyRow->Close();
		return flight;
	}

	DataTable^ Database::Seats(int flightId) {
		ConnGuard guard(false);
		OdbcCommand^ cmd = gcnew OdbcCommand(
			L"SELECT seat_id, seat_number, seat_class, seat_status, locked_by FROM Seat WHERE flight_id = @id ORDER BY seat_number", guard.Get());
		cmd->Parameters->Add(L"@id", OdbcType::Int)->Value = flightId;
		OdbcDataAdapter^ adapter = Adapt(cmd);
		DataTable^ table = gcnew DataTable();
		adapter->Fill(table);
		return table;
	}

	FareQuote^ Database::Quote(Decimal economyBase, String^ cabin, String^ promo, bool insurance, String^% error) {
		error = nullptr;
		FareQuote^ quote = gcnew FareQuote();
		String^ tier = cabin == nullptr ? L"Economy" : cabin->Trim();
		if (tier == L"VIP" || tier == L"Business")
			quote->Base = Decimal::Round(economyBase * Decimal(18) / 10, 2);
		else if (tier == L"Preferred")
			quote->Base = Decimal::Round(economyBase * Decimal(125) / 100, 2);
		else
			quote->Base = economyBase;
		quote->Discount = Decimal(0);
		quote->Insurance = insurance ? Decimal(299) : Decimal(0);
		quote->Note = L"";
		if (!String::IsNullOrWhiteSpace(promo)) {
			String^ code = promo->Trim()->ToUpperInvariant();
			if (code == L"AERO10") {
				quote->Discount = Decimal::Round(quote->Base * 10 / 100, 2);
				quote->Note = L"AERO10 takes 10% off the fare.";
			}
			else if (code == L"SENIOR") {
				quote->Discount = Decimal::Round(quote->Base * 20 / 100, 2);
				quote->Note = L"Senior citizen discount: 20% off the fare.";
			}
			else {
				error = L"That promo code is not recognized.";
				return nullptr;
			}
		}
		Decimal taxable = quote->Base - quote->Discount;
		quote->Taxes = Decimal::Round(taxable * 12 / 100, 2);
		quote->Fees = Decimal(185);
		quote->Total = taxable + quote->Taxes + quote->Fees + quote->Insurance;
		if (quote->Insurance > 0) {
			if (!String::IsNullOrEmpty(quote->Note)) quote->Note += L"  ";
			quote->Note += L"Travel insurance PHP 299 included.";
		}
		return quote;
	}

	bool Database::LockSeat(int flightId, int seatId, int customerId, String^% error) {
		error = nullptr;
		ConnGuard guard(false);
		OdbcTransaction^ tx = guard.Get()->BeginTransaction();
		try {
			OdbcCommand^ clear = gcnew OdbcCommand(
				L"UPDATE Seat SET seat_status = N'Available', locked_by = NULL, locked_at = NULL "
				L"WHERE locked_by = @cid AND seat_status = N'Locked' AND seat_id <> @id", guard.Get(), tx);
			clear->Parameters->Add(L"@cid", OdbcType::Int)->Value = customerId;
			clear->Parameters->Add(L"@id", OdbcType::Int)->Value = seatId;
			ExecCmd(clear);
			OdbcCommand^ holdCmd = gcnew OdbcCommand(
				L"UPDATE Seat SET seat_status = N'Locked', locked_by = @cid, locked_at = GETDATE() "
				L"WHERE seat_id = @id AND flight_id = @fid AND (seat_status = N'Available' OR (seat_status = N'Locked' AND locked_by = @cid))",
				guard.Get(), tx);
			holdCmd->Parameters->Add(L"@cid", OdbcType::Int)->Value = customerId;
			holdCmd->Parameters->Add(L"@id", OdbcType::Int)->Value = seatId;
			holdCmd->Parameters->Add(L"@fid", OdbcType::Int)->Value = flightId;
			int rows = ExecCmd(holdCmd);
			if (rows == 0) {
				tx->Rollback();
				error = L"That seat was just taken. Please choose another.";
				return false;
			}
			tx->Commit();
			Audit(customerId.ToString(), L"SEAT_LOCK", L"Seat", seatId.ToString(), L"Seat held for payment.");
			return true;
		}
		catch (Exception^ ex) {
			try { tx->Rollback(); } catch (Exception^) {}
			error = Friendly(ex);
			return false;
		}
	}

	void Database::ReleaseSeat(int seatId, int customerId) {
		ConnGuard guard(false);
		OdbcCommand^ cmd = gcnew OdbcCommand(
			L"UPDATE Seat SET seat_status = N'Available', locked_by = NULL, locked_at = NULL "
			L"WHERE seat_id = @id AND locked_by = @cid AND seat_status = N'Locked'", guard.Get());
		cmd->Parameters->Add(L"@id", OdbcType::Int)->Value = seatId;
		cmd->Parameters->Add(L"@cid", OdbcType::Int)->Value = customerId;
		int rows = ExecCmd(cmd);
		if (rows > 0) Audit(customerId.ToString(), L"SEAT_UNLOCK", L"Seat", seatId.ToString(), L"Hold released.");
	}

	static String^ UniquePnr(OdbcConnection^ con, OdbcTransaction^ tx) {
		OdbcCommand^ cmd = gcnew OdbcCommand(L"SELECT COUNT(1) FROM Reservation WHERE pnr_code = @p", con, tx);
		cmd->Parameters->Add(L"@p", OdbcType::VarChar, 12);
		Random^ random = gcnew Random(Guid::NewGuid().GetHashCode());
		for (int i = 0; i < 12; i++) {
			String^ code = L"AE-" + random->Next(10000, 99999).ToString();
			cmd->Parameters[L"@p"]->Value = code;
			if (Convert::ToInt32(ScalarCmd(cmd)) == 0) return code;
		}
		throw gcnew InvalidOperationException(L"Could not assign a booking code.");
	}

	int Database::CompleteBooking(Session^ session, BookingDraft^ draft, String^% error) {
		error = nullptr;
		ConnGuard guard(false);
		OdbcTransaction^ tx = guard.Get()->BeginTransaction();
		try {
			OdbcCommand^ seat = gcnew OdbcCommand(
				L"UPDATE Seat SET seat_status = N'Booked', locked_by = NULL, locked_at = NULL "
				L"WHERE seat_id = @id AND flight_id = @fid AND seat_status = N'Locked' AND locked_by = @cid",
				guard.Get(), tx);
			seat->Parameters->Add(L"@id", OdbcType::Int)->Value = draft->SeatId;
			seat->Parameters->Add(L"@fid", OdbcType::Int)->Value = draft->Flight->FlightId;
			seat->Parameters->Add(L"@cid", OdbcType::Int)->Value = session->CustomerId;
			if (ExecCmd(seat) == 0) {
				tx->Rollback();
				error = L"The seat hold expired. Choose the seat again.";
				return 0;
			}
			String^ pnr = UniquePnr(guard.Get(), tx);
			OdbcCommand^ reserve = gcnew OdbcCommand(
				L"INSERT INTO Reservation (pnr_code, booking_date, reservation_status, total_amount, base_fare, taxes, fees, discount, promo_code, customer_id, seat_id, flight_id) "
				L"VALUES (@pnr, GETDATE(), N'Confirmed', @total, @base, @tax, @fee, @off, @promo, @cid, @seat, @flight); "
				L"SELECT CAST(SCOPE_IDENTITY() AS INT);", guard.Get(), tx);
			reserve->Parameters->Add(L"@pnr", OdbcType::VarChar, 8)->Value = pnr;
			OdbcParameter^ pTotal = reserve->Parameters->Add(L"@total", OdbcType::Decimal); pTotal->Precision = 12; pTotal->Scale = 2; pTotal->Value = draft->Fare->Total;
			OdbcParameter^ pBase = reserve->Parameters->Add(L"@base", OdbcType::Decimal); pBase->Precision = 12; pBase->Scale = 2; pBase->Value = draft->Fare->Base;
			OdbcParameter^ pTax = reserve->Parameters->Add(L"@tax", OdbcType::Decimal); pTax->Precision = 12; pTax->Scale = 2; pTax->Value = draft->Fare->Taxes;
			OdbcParameter^ pFee = reserve->Parameters->Add(L"@fee", OdbcType::Decimal); pFee->Precision = 12; pFee->Scale = 2; pFee->Value = draft->Fare->Fees;
			OdbcParameter^ pOff = reserve->Parameters->Add(L"@off", OdbcType::Decimal); pOff->Precision = 12; pOff->Scale = 2; pOff->Value = draft->Fare->Discount;
			reserve->Parameters->Add(L"@promo", OdbcType::VarChar, 20)->Value = String::IsNullOrWhiteSpace(draft->Promo) ? (Object^)DBNull::Value : draft->Promo->Trim()->ToUpperInvariant();
			reserve->Parameters->Add(L"@cid", OdbcType::Int)->Value = session->CustomerId;
			reserve->Parameters->Add(L"@seat", OdbcType::Int)->Value = draft->SeatId;
			reserve->Parameters->Add(L"@flight", OdbcType::Int)->Value = draft->Flight->FlightId;
			int reservationId = ExecuteInsert(reserve);

			OdbcCommand^ person = gcnew OdbcCommand(
				L"INSERT INTO Passenger (first_name, last_name, date_of_birth, nationality, gender, reservation_id) "
				L"VALUES (@first, @last, @dob, @nation, @gender, @rid); SELECT CAST(SCOPE_IDENTITY() AS INT);", guard.Get(), tx);
			person->Parameters->Add(L"@first", OdbcType::NVarChar, 60)->Value = draft->FirstName->Trim();
			person->Parameters->Add(L"@last", OdbcType::NVarChar, 60)->Value = draft->LastName->Trim();
			person->Parameters->Add(L"@dob", OdbcType::Date)->Value = draft->Dob.Date;
			person->Parameters->Add(L"@nation", OdbcType::VarChar, 60)->Value = draft->Nationality;
			person->Parameters->Add(L"@gender", OdbcType::VarChar, 20)->Value = draft->Gender;
			person->Parameters->Add(L"@rid", OdbcType::Int)->Value = reservationId;
			int passengerId = ExecuteInsert(person);

			OdbcCommand^ document = gcnew OdbcCommand(
				L"INSERT INTO TravelDocument (document_type, document_number, verification_status, uploaded_at, passenger_id) "
				L"VALUES (@type, @num, N'Verified', GETDATE(), @pid)", guard.Get(), tx);
			document->Parameters->Add(L"@type", OdbcType::VarChar, 40)->Value = draft->DocType;
			document->Parameters->Add(L"@num", OdbcType::VarChar, 40)->Value = draft->DocNumber->Trim()->ToUpperInvariant();
			document->Parameters->Add(L"@pid", OdbcType::Int)->Value = passengerId;
			ExecCmd(document);

			String^ reference = draft->PayMethod == L"Card"
				? L"PAY-" + draft->PayHint
				: (draft->PayMethod == L"Maya" ? L"MY-" : L"GC-") + RandomCode(8);
			OdbcCommand^ payment = gcnew OdbcCommand(
				L"INSERT INTO Payment (payment_reference, amount, payment_method, payment_status, paid_at, reservation_id) "
				L"VALUES (@ref, @amt, @method, N'Paid', GETDATE(), @rid); SELECT CAST(SCOPE_IDENTITY() AS INT);", guard.Get(), tx);
			payment->Parameters->Add(L"@ref", OdbcType::VarChar, 40)->Value = reference;
			OdbcParameter^ pAmt = payment->Parameters->Add(L"@amt", OdbcType::Decimal); pAmt->Precision = 12; pAmt->Scale = 2; pAmt->Value = draft->Fare->Total;
			payment->Parameters->Add(L"@method", OdbcType::VarChar, 30)->Value = draft->PayMethod;
			payment->Parameters->Add(L"@rid", OdbcType::Int)->Value = reservationId;
			int paymentId = ExecuteInsert(payment);

			String^ ticketNo = L"809" + RandomCode(5) + RandomCode(5);
			OdbcCommand^ ticket = gcnew OdbcCommand(
				L"INSERT INTO Ticket (ticket_number, issued_at, ticket_status, reservation_id) VALUES (@no, GETDATE(), N'Issued', @rid)", guard.Get(), tx);
			ticket->Parameters->Add(L"@no", OdbcType::VarChar, 20)->Value = ticketNo;
			ticket->Parameters->Add(L"@rid", OdbcType::Int)->Value = reservationId;
			ExecCmd(ticket);

			String^ receiptNo = L"OR-" + DateTime::Now.ToString(L"yyyyMMdd") + L"-" + RandomCode(4);
			OdbcCommand^ receipt = gcnew OdbcCommand(
				L"INSERT INTO Receipt (receipt_number, payment_id, reservation_id, amount, status, issued_at) "
				L"VALUES (@no, @pid, @rid, @amt, N'Issued', GETDATE())", guard.Get(), tx);
			receipt->Parameters->Add(L"@no", OdbcType::VarChar, 30)->Value = receiptNo;
			receipt->Parameters->Add(L"@pid", OdbcType::Int)->Value = paymentId;
			receipt->Parameters->Add(L"@rid", OdbcType::Int)->Value = reservationId;
			OdbcParameter^ rAmt = receipt->Parameters->Add(L"@amt", OdbcType::Decimal); rAmt->Precision = 12; rAmt->Scale = 2; rAmt->Value = draft->Fare->Total;
			ExecCmd(receipt);

			if (draft->WantInsurance && draft->Fare != nullptr && draft->Fare->Insurance > 0) {
				OdbcCommand^ ins = gcnew OdbcCommand(
					L"INSERT INTO Insurance (reservation_id, plan_name, premium, status) VALUES (@rid, N'AeroEase Travel Shield', @prem, N'Active')",
					guard.Get(), tx);
				ins->Parameters->Add(L"@rid", OdbcType::Int)->Value = reservationId;
				OdbcParameter^ prem = ins->Parameters->Add(L"@prem", OdbcType::Decimal);
				prem->Precision = 10;
				prem->Scale = 2;
				prem->Value = draft->Fare->Insurance;
				ExecCmd(ins);
			}

			String^ body = draft->FirstName + L", booking " + pnr + L" is confirmed. "
				+ draft->Flight->FlightNumber + L" " + draft->Flight->OriginCode + L" to " + draft->Flight->DestCode
				+ L", seat " + draft->SeatNumber + L". Ticket " + ticketNo + L".";
			OdbcCommand^ mail = gcnew OdbcCommand(
				L"INSERT INTO EmailLog (recipient, subject, body, sent_at, reservation_id) VALUES (@to, @subject, @body, GETDATE(), @rid)", guard.Get(), tx);
			mail->Parameters->Add(L"@to", OdbcType::VarChar, 120)->Value = session->Email;
			mail->Parameters->Add(L"@subject", OdbcType::NVarChar, 200)->Value = L"Your AeroEase booking " + pnr;
			mail->Parameters->Add(L"@body", OdbcType::NVarChar, -1)->Value = body;
			mail->Parameters->Add(L"@rid", OdbcType::Int)->Value = reservationId;
			ExecCmd(mail);

			OdbcCommand^ audit = gcnew OdbcCommand(
				L"INSERT INTO AuditLog (actor, action, entity_name, entity_id, details, created_at) "
				L"VALUES (@actor, N'BOOKING_CREATED', N'Reservation', @id, @details, GETDATE())", guard.Get(), tx);
			audit->Parameters->Add(L"@actor", OdbcType::NVarChar, 120)->Value = session->Email;
			audit->Parameters->Add(L"@id", OdbcType::NVarChar, 40)->Value = reservationId.ToString();
			audit->Parameters->Add(L"@details", OdbcType::NVarChar, 400)->Value = L"PNR " + pnr + L" paid by " + draft->PayMethod + L".";
			ExecCmd(audit);
			tx->Commit();
			draft->Held = false;
			return reservationId;
		}
		catch (Exception^ ex) {
			try { tx->Rollback(); } catch (Exception^) {}
			try { ReleaseSeat(draft->SeatId, session->CustomerId); } catch (Exception^) {}
			draft->Held = false;
			Audit(session->Email, L"BOOKING_FAILED", L"Reservation", L"", ex->Message);
			error = L"The booking was rolled back and the seat was released. " + Friendly(ex);
			return 0;
		}
	}

	void Database::DeclinePayment(Session^ session, BookingDraft^ draft, String^ reason) {
		try {
			ConnGuard guard(false);
			OdbcCommand^ cmd = gcnew OdbcCommand(
				L"INSERT INTO Payment (payment_reference, amount, payment_method, payment_status, paid_at, reservation_id) "
				L"VALUES (@ref, @amt, @method, N'Declined', GETDATE(), NULL)", guard.Get());
			cmd->Parameters->Add(L"@ref", OdbcType::VarChar, 40)->Value = L"DEC-" + RandomCode(6);
			OdbcParameter^ amount = cmd->Parameters->Add(L"@amt", OdbcType::Decimal);
			amount->Precision = 12;
			amount->Scale = 2;
			amount->Value = draft->Fare == nullptr ? Decimal(0) : draft->Fare->Total;
			cmd->Parameters->Add(L"@method", OdbcType::VarChar, 30)->Value = draft->PayMethod;
			ExecCmd(cmd);
		}
		catch (Exception^) {
		}
		ReleaseSeat(draft->SeatId, session->CustomerId);
		draft->Held = false;
		Audit(session->Email, L"PAYMENT_DECLINED", L"Payment", draft->SeatId.ToString(), reason);
	}

	DataTable^ Database::MyBookings(int customerId, String^ query, String^ status) {
		String^ q = query == nullptr ? L"" : query->Trim()->Replace(L"%", L"")->Replace(L"_", L"");
		ConnGuard guard(false);
		OdbcCommand^ cmd = gcnew OdbcCommand(
			L"SELECT r.reservation_id, r.pnr_code AS PNR, f.flight_number AS Flight, "
			L"CONCAT(o.airport_code, ' - ', d.airport_code) AS Route, f.departure_time AS Departure, "
			L"s.seat_number AS Seat, s.seat_class AS Cabin, CONCAT(p.first_name, ' ', p.last_name) AS Passenger, "
			L"r.reservation_status AS Status, r.total_amount AS Total "
			L"FROM Reservation r "
			L"JOIN Flight f ON f.flight_id = r.flight_id "
			L"JOIN Airport o ON o.airport_id = f.origin_airport_id "
			L"JOIN Airport d ON d.airport_id = f.destination_airport_id "
			L"JOIN Seat s ON s.seat_id = r.seat_id "
			L"JOIN Passenger p ON p.reservation_id = r.reservation_id "
			L"WHERE r.customer_id = @cid AND (@status = N'All' OR r.reservation_status = @status) "
			L"AND (@q = N'' OR r.pnr_code LIKE @like OR p.last_name LIKE @like OR f.flight_number LIKE @like "
			L"OR o.city LIKE @like OR d.city LIKE @like) "
			L"ORDER BY f.departure_time DESC", guard.Get());
		cmd->Parameters->Add(L"@cid", OdbcType::Int)->Value = customerId;
		cmd->Parameters->Add(L"@status", OdbcType::NVarChar, 20)->Value = String::IsNullOrWhiteSpace(status) ? L"All" : status;
		cmd->Parameters->Add(L"@q", OdbcType::NVarChar, 80)->Value = q;
		cmd->Parameters->Add(L"@like", OdbcType::NVarChar, 80)->Value = L"%" + q + L"%";
		OdbcDataAdapter^ adapter = Adapt(cmd);
		DataTable^ table = gcnew DataTable();
		adapter->Fill(table);
		return table;
	}

	BookingView^ Database::LoadBooking(int reservationId, int customerId) {
		ConnGuard guard(false);
		OdbcCommand^ cmd = gcnew OdbcCommand(
			L"SELECT r.reservation_id, r.pnr_code, r.reservation_status, r.booking_date, r.base_fare, r.taxes, r.fees, r.discount, r.total_amount, "
			L"f.flight_number, f.departure_time, f.arrival_time, o.airport_code, o.city, d.airport_code, d.city, "
			L"s.seat_number, s.seat_class, p.first_name, p.last_name, p.date_of_birth, p.nationality, p.gender, "
			L"td.document_type, td.document_number, t.ticket_number, t.ticket_status, rc.receipt_number, rc.status, "
			L"pay.payment_method, pay.payment_status, pay.payment_reference, c.email, "
			L"ins.plan_name, ins.premium "
			L"FROM Reservation r "
			L"JOIN Customer c ON c.customer_id = r.customer_id "
			L"JOIN Flight f ON f.flight_id = r.flight_id "
			L"JOIN Airport o ON o.airport_id = f.origin_airport_id "
			L"JOIN Airport d ON d.airport_id = f.destination_airport_id "
			L"JOIN Seat s ON s.seat_id = r.seat_id "
			L"JOIN Passenger p ON p.reservation_id = r.reservation_id "
			L"LEFT JOIN TravelDocument td ON td.passenger_id = p.passenger_id "
			L"LEFT JOIN Ticket t ON t.reservation_id = r.reservation_id "
			L"LEFT JOIN Receipt rc ON rc.reservation_id = r.reservation_id "
			L"LEFT JOIN Payment pay ON pay.payment_id = (SELECT MAX(payment_id) FROM Payment WHERE reservation_id = r.reservation_id) "
			L"LEFT JOIN Insurance ins ON ins.reservation_id = r.reservation_id "
			L"WHERE r.reservation_id = @id AND r.customer_id = @cid", guard.Get());
		cmd->Parameters->Add(L"@id", OdbcType::Int)->Value = reservationId;
		cmd->Parameters->Add(L"@cid", OdbcType::Int)->Value = customerId;
		OdbcDataReader^ rd = ReadCmd(cmd);
		if (!rd->Read()) { rd->Close(); return nullptr; }
		BookingView^ view = gcnew BookingView();
		view->ReservationId = AsInt(rd, 0);
		view->Pnr = Cell(rd, L"pnr_code");
		view->Status = Cell(rd, L"reservation_status");
		view->BookedAt = AsWhen(rd, rd->GetOrdinal(L"booking_date"));
		view->Base = AsMoney(rd, rd->GetOrdinal(L"base_fare"));
		view->Taxes = AsMoney(rd, rd->GetOrdinal(L"taxes"));
		view->Fees = AsMoney(rd, rd->GetOrdinal(L"fees"));
		view->Discount = AsMoney(rd, rd->GetOrdinal(L"discount"));
		view->Total = AsMoney(rd, rd->GetOrdinal(L"total_amount"));
		view->FlightNumber = Cell(rd, L"flight_number");
		view->Depart = AsWhen(rd, rd->GetOrdinal(L"departure_time"));
		view->Arrive = AsWhen(rd, rd->GetOrdinal(L"arrival_time"));
		view->OriginCode = Cell(rd, L"airport_code");
		view->OriginCity = AsText(rd, 13);
		view->DestCode = AsText(rd, 14);
		view->DestCity = AsText(rd, 15);
		view->Seat = Cell(rd, L"seat_number");
		view->Cabin = Cell(rd, L"seat_class");
		view->Passenger = AsText(rd, 18) + L" " + AsText(rd, 19);
		view->Dob = AsWhen(rd, rd->GetOrdinal(L"date_of_birth"));
		view->Nationality = Cell(rd, L"nationality");
		view->Gender = Cell(rd, L"gender");
		view->Document = Cell(rd, L"document_type") + L" " + Cell(rd, L"document_number");
		view->Ticket = Cell(rd, L"ticket_number");
		view->TicketStatus = Cell(rd, L"ticket_status");
		view->Receipt = Cell(rd, L"receipt_number");
		view->ReceiptStatus = Cell(rd, L"status");
		view->PaymentMethod = Cell(rd, L"payment_method");
		view->PaymentStatus = Cell(rd, L"payment_status");
		view->PaymentRef = Cell(rd, L"payment_reference");
		view->Email = Cell(rd, L"email");
		int planOrdinal = rd->GetOrdinal(L"plan_name");
		int premOrdinal = rd->GetOrdinal(L"premium");
		view->InsurancePlan = rd->IsDBNull(planOrdinal) ? L"" : AsText(rd, planOrdinal);
		view->InsurancePremium = rd->IsDBNull(premOrdinal) ? Decimal(0) : AsMoney(rd, premOrdinal);
		view->CabinPerks = CabinPerks(view->Cabin);
		view->CanEdit = view->Status == L"Confirmed" && view->Depart > DateTime::Now;
		rd->Close();
		return view;
	}

	bool Database::UpdatePassenger(int customerId, int reservationId, String^ first, String^ last, DateTime dob, String^ gender, String^ nationality, String^ docType, String^ docNumber, String^% error) {
		error = nullptr;
		BookingView^ existing = LoadBooking(reservationId, customerId);
		if (existing == nullptr) { error = L"That booking was not found."; return false; }
		if (!existing->CanEdit) { error = L"This booking can no longer be changed."; return false; }
		ConnGuard guard(false);
		OdbcTransaction^ tx = guard.Get()->BeginTransaction();
		try {
			OdbcCommand^ person = gcnew OdbcCommand(
				L"UPDATE Passenger SET first_name = @first, last_name = @last, date_of_birth = @dob, nationality = @nation, gender = @gender "
				L"WHERE reservation_id = @rid", guard.Get(), tx);
			person->Parameters->Add(L"@first", OdbcType::NVarChar, 60)->Value = first->Trim();
			person->Parameters->Add(L"@last", OdbcType::NVarChar, 60)->Value = last->Trim();
			person->Parameters->Add(L"@dob", OdbcType::Date)->Value = dob.Date;
			person->Parameters->Add(L"@nation", OdbcType::VarChar, 60)->Value = nationality;
			person->Parameters->Add(L"@gender", OdbcType::VarChar, 20)->Value = gender;
			person->Parameters->Add(L"@rid", OdbcType::Int)->Value = reservationId;
			ExecCmd(person);
			OdbcCommand^ document = gcnew OdbcCommand(
				L"UPDATE TravelDocument SET document_type = @type, document_number = @num, uploaded_at = GETDATE() "
				L"WHERE passenger_id = (SELECT passenger_id FROM Passenger WHERE reservation_id = @rid LIMIT 1)", guard.Get(), tx);
			document->Parameters->Add(L"@type", OdbcType::VarChar, 40)->Value = docType;
			document->Parameters->Add(L"@num", OdbcType::VarChar, 40)->Value = docNumber->Trim()->ToUpperInvariant();
			document->Parameters->Add(L"@rid", OdbcType::Int)->Value = reservationId;
			ExecCmd(document);
			tx->Commit();
			Audit(customerId.ToString(), L"PASSENGER_UPDATED", L"Reservation", reservationId.ToString(), L"Passenger details saved.");
			return true;
		}
		catch (Exception^ ex) {
			try { tx->Rollback(); } catch (Exception^) {}
			error = Friendly(ex);
			return false;
		}
	}

	bool Database::CheckIn(int customerId, int reservationId, String^ actorEmail, String^% error) {
		error = nullptr;
		BookingView^ booking = LoadBooking(reservationId, customerId);
		if (booking == nullptr) {
			error = L"That booking was not found.";
			return false;
		}
		if (booking->Status != L"Confirmed") {
			error = L"Only confirmed bookings can be checked in.";
			return false;
		}
		if (String::IsNullOrWhiteSpace(booking->Ticket)) {
			error = L"An e-ticket must be issued before check-in.";
			return false;
		}
		DateTime depart = booking->Depart;
		if (depart < DateTime::Now.AddHours(-3)) {
			error = L"This flight has already departed or is past the check-in window.";
			return false;
		}
		if (depart > DateTime::Now.AddHours(48)) {
			error = L"Online check-in opens 48 hours before departure.";
			return false;
		}
		ConnGuard guard(false);
		OdbcTransaction^ tx = guard.Get()->BeginTransaction();
		try {
			OdbcCommand^ res = gcnew OdbcCommand(
				L"UPDATE Reservation SET reservation_status = N'Checked In' WHERE reservation_id = @id AND customer_id = @cid", guard.Get(), tx);
			res->Parameters->Add(L"@id", OdbcType::Int)->Value = reservationId;
			res->Parameters->Add(L"@cid", OdbcType::Int)->Value = customerId;
			if (ExecCmd(res) < 1) {
				tx->Rollback();
				error = L"Check-in could not be completed.";
				return false;
			}
			OdbcCommand^ ticket = gcnew OdbcCommand(
				L"UPDATE Ticket SET ticket_status = N'Checked In' WHERE reservation_id = @id", guard.Get(), tx);
			ticket->Parameters->Add(L"@id", OdbcType::Int)->Value = reservationId;
			ExecCmd(ticket);
			tx->Commit();
			Audit(actorEmail, L"CHECKIN", L"Reservation", booking->Pnr, L"Passenger checked in online.");
			return true;
		}
		catch (Exception^ ex) {
			try { tx->Rollback(); }
			catch (Exception^) {}
			error = Friendly(ex);
			return false;
		}
	}

	bool Database::ArchiveBooking(int customerId, int reservationId, String^% error) {
		error = nullptr;
		ConnGuard guard(false);
		OdbcTransaction^ tx = guard.Get()->BeginTransaction();
		try {
			OdbcCommand^ find = gcnew OdbcCommand(
				L"SELECT seat_id, reservation_status FROM Reservation WHERE reservation_id = @id AND customer_id = @cid", guard.Get(), tx);
			find->Parameters->Add(L"@id", OdbcType::Int)->Value = reservationId;
			find->Parameters->Add(L"@cid", OdbcType::Int)->Value = customerId;
			OdbcDataReader^ rd = ReadCmd(find);
			if (!rd->Read()) {
				rd->Close();
				tx->Rollback();
				error = L"That booking was not found.";
				return false;
			}
			int seatId = AsInt(rd, 0);
			String^ status = AsText(rd, 1);
			rd->Close();
			if (status != L"Confirmed") {
				tx->Rollback();
				error = L"Only a confirmed booking can be archived.";
				return false;
			}
			OdbcCommand^ archive = gcnew OdbcCommand(
				L"UPDATE Reservation SET reservation_status = N'Archived' WHERE reservation_id = @id", guard.Get(), tx);
			archive->Parameters->Add(L"@id", OdbcType::Int)->Value = reservationId;
			ExecCmd(archive);
			OdbcCommand^ seat = gcnew OdbcCommand(
				L"UPDATE Seat SET seat_status = N'Available', locked_by = NULL, locked_at = NULL WHERE seat_id = @id", guard.Get(), tx);
			seat->Parameters->Add(L"@id", OdbcType::Int)->Value = seatId;
			ExecCmd(seat);
			OdbcCommand^ ticket = gcnew OdbcCommand(L"UPDATE Ticket SET ticket_status = N'Void' WHERE reservation_id = @id", guard.Get(), tx);
			ticket->Parameters->Add(L"@id", OdbcType::Int)->Value = reservationId;
			ExecCmd(ticket);
			OdbcCommand^ payment = gcnew OdbcCommand(
				L"UPDATE Payment SET payment_status = N'Refunded' WHERE reservation_id = @id AND payment_status = N'Paid'", guard.Get(), tx);
			payment->Parameters->Add(L"@id", OdbcType::Int)->Value = reservationId;
			ExecCmd(payment);
			OdbcCommand^ receipt = gcnew OdbcCommand(L"UPDATE Receipt SET status = N'Void' WHERE reservation_id = @id", guard.Get(), tx);
			receipt->Parameters->Add(L"@id", OdbcType::Int)->Value = reservationId;
			ExecCmd(receipt);
			tx->Commit();
			Audit(customerId.ToString(), L"BOOKING_ARCHIVED", L"Reservation", reservationId.ToString(), L"Seat returned to inventory.");
			return true;
		}
		catch (Exception^ ex) {
			try { tx->Rollback(); } catch (Exception^) {}
			error = Friendly(ex);
			return false;
		}
	}

	DataTable^ Database::Inventory(DateTime day) {
		ConnGuard guard(false);
		OdbcCommand^ cmd = gcnew OdbcCommand(
			L"SELECT f.flight_number AS Flight, CONCAT(o.airport_code, ' - ', d.airport_code) AS Route, "
			L"f.departure_time AS Departure, a.model AS Aircraft, "
			L"SUM(CASE WHEN s.seat_status = N'Available' THEN 1 ELSE 0 END) AS OpenSeats, "
			L"SUM(CASE WHEN s.seat_status = N'Booked' THEN 1 ELSE 0 END) AS Booked, "
			L"f.base_fare AS EconomyFare "
			L"FROM Flight f "
			L"JOIN Airport o ON o.airport_id = f.origin_airport_id "
			L"JOIN Airport d ON d.airport_id = f.destination_airport_id "
			L"JOIN Aircraft a ON a.aircraft_id = f.aircraft_id "
			L"JOIN Seat s ON s.flight_id = f.flight_id "
			L"WHERE f.departure_time >= @day AND f.departure_time < @next "
			L"GROUP BY f.flight_number, o.airport_code, d.airport_code, f.departure_time, a.model, f.base_fare "
			L"ORDER BY f.departure_time, f.flight_number", guard.Get());
		cmd->Parameters->Add(L"@day", OdbcType::DateTime)->Value = day.Date;
		cmd->Parameters->Add(L"@next", OdbcType::DateTime)->Value = day.Date.AddDays(1);
		OdbcDataAdapter^ adapter = Adapt(cmd);
		DataTable^ table = gcnew DataTable();
		adapter->Fill(table);
		return table;
	}

	DataTable^ Database::RecentAudit(String^ email) {
		ConnGuard guard(false);
		OdbcCommand^ cmd = gcnew OdbcCommand(
			L"SELECT created_at AS WhenDone, action AS Action, entity_name AS Record, details AS Details "
			L"FROM AuditLog WHERE actor = @email OR actor = (SELECT CAST(customer_id AS CHAR(20)) COLLATE utf8mb4_unicode_ci FROM Customer WHERE email = @email) "
			L"ORDER BY audit_id DESC LIMIT 8", guard.Get());
		cmd->Parameters->Add(L"@email", OdbcType::NVarChar, 120)->Value = email;
		OdbcDataAdapter^ adapter = Adapt(cmd);
		DataTable^ table = gcnew DataTable();
		adapter->Fill(table);
		return table;
	}

	static String^ MysqlBin(String^ fileName) {
		array<String^>^ roots = gcnew array<String^>{
			L"C:\\xampp\\mysql\\bin\\",
			L"C:\\Program Files\\MariaDB 11.4\\bin\\",
			L"C:\\Program Files\\MariaDB 10.11\\bin\\",
			L"C:\\Program Files\\MySQL\\MySQL Server 8.0\\bin\\"
		};
		for each (String^ root in roots) {
			String^ path = root + fileName;
			if (File::Exists(path)) return path;
		}
		return L"C:\\xampp\\mysql\\bin\\" + fileName;
	}

	static void RunMysqlTool(String^ file, String^ args) {
		if (!File::Exists(file)) throw gcnew InvalidOperationException(L"MySQL tools were not found. Start XAMPP MySQL or install MariaDB/MySQL client tools (mysqldump.exe and mysql.exe).");
		ProcessStartInfo^ info = gcnew ProcessStartInfo();
		info->FileName = file;
		info->Arguments = args;
		info->UseShellExecute = false;
		info->CreateNoWindow = true;
		info->RedirectStandardError = true;
		Process^ process = Process::Start(info);
		String^ err = process->StandardError->ReadToEnd();
		if (!process->WaitForExit(180000)) throw gcnew InvalidOperationException(L"MySQL took too long to finish.");
		if (process->ExitCode != 0) {
			String^ detail = String::IsNullOrWhiteSpace(err) ? L"MySQL returned an error." : err->Trim();
			if (detail->Length > 280) detail = detail->Substring(0, 280);
			throw gcnew InvalidOperationException(detail);
		}
	}

	bool Database::Backup(String^ path, String^% error) {
		error = nullptr;
		if (!SafeBak(path)) { error = L"Choose a .sql file name."; return false; }
		try {
			String^ folder = Path::GetDirectoryName(path);
			if (!String::IsNullOrEmpty(folder) && !Directory::Exists(folder)) Directory::CreateDirectory(folder);
			RunMysqlTool(MysqlBin(L"mysqldump.exe"),
				L"-u root --default-character-set=utf8mb4 --single-transaction --databases aeroease_passenger --result-file=\"" + path + L"\"");
			Audit(L"passenger", L"BACKUP", L"Database", L"aeroease_passenger", path);
			return true;
		}
		catch (Exception^ ex) {
			error = L"The backup did not complete. " + ex->Message;
			return false;
		}
	}

	bool Database::Restore(String^ path, String^ actor, String^% error) {
		error = nullptr;
		if (!SafeBak(path) || !File::Exists(path)) { error = L"Choose a valid AeroEase .sql file."; return false; }
		try {
			String^ script = File::ReadAllText(path);
			if (script->IndexOf(L"aeroease_passenger", StringComparison::OrdinalIgnoreCase) < 0
				|| script->IndexOf(L"CREATE TABLE", StringComparison::OrdinalIgnoreCase) < 0) {
				error = L"That file is not an AeroEase SQL backup. Use a backup made in this app.";
				return false;
			}
			OdbcConnection::ReleaseObjectPool();
			String^ mysql = MysqlBin(L"mysql.exe");
			RunMysqlTool(L"C:\\Windows\\System32\\cmd.exe",
				L"/c \"\"" + mysql + L"\" -u root --default-character-set=utf8mb4 < \"" + path + L"\"\"");
			Audit(actor, L"RESTORE", L"Database", L"aeroease_passenger", path);
			return true;
		}
		catch (Exception^ ex) {
			error = L"Restore stopped. " + ex->Message;
			return false;
		}
	}
}
