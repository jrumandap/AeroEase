CREATE TABLE admins (
    admin_id SERIAL PRIMARY KEY,
    first_name VARCHAR(80) NOT NULL,
    middle_name VARCHAR(80),
    last_name VARCHAR(80) NOT NULL,
    username VARCHAR(60) NOT NULL UNIQUE,
    email VARCHAR(120) NOT NULL UNIQUE,
    contact_number VARCHAR(20),
    password VARCHAR(255) NOT NULL,
    role VARCHAR(20) NOT NULL DEFAULT 'admin',
    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE clients (
    client_id SERIAL PRIMARY KEY,
    first_name VARCHAR(80) NOT NULL,
    middle_name VARCHAR(80),
    last_name VARCHAR(80) NOT NULL,
    username VARCHAR(60) NOT NULL UNIQUE,
    email VARCHAR(120) NOT NULL UNIQUE,
    contact_number VARCHAR(20),
    password VARCHAR(255) NOT NULL,
    role VARCHAR(20) NOT NULL DEFAULT 'client',
    gender VARCHAR(20),
    nationality VARCHAR(60) DEFAULT 'Filipino',
    document_type VARCHAR(40) DEFAULT 'Passport',
    document_number VARCHAR(50),
    date_of_birth DATE,
    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE airports (
    airport_code VARCHAR(10) PRIMARY KEY,
    city VARCHAR(80) NOT NULL,
    airport_name VARCHAR(140) NOT NULL
);

CREATE TABLE flights (
    flight_id SERIAL PRIMARY KEY,
    flight_number VARCHAR(20) NOT NULL UNIQUE,
    airline VARCHAR(100) NOT NULL DEFAULT 'AeroEase Airlines',
    origin_code VARCHAR(10) NOT NULL REFERENCES airports(airport_code),
    destination_code VARCHAR(10) NOT NULL REFERENCES airports(airport_code),
    departure_time TIMESTAMP NOT NULL,
    arrival_time TIMESTAMP NOT NULL,
    base_fare NUMERIC(12, 2) NOT NULL,
    aircraft VARCHAR(60) NOT NULL,
    status VARCHAR(30) NOT NULL DEFAULT 'Scheduled'
);

CREATE TABLE flight_seats (
    seat_id SERIAL PRIMARY KEY,
    flight_id INT NOT NULL REFERENCES flights(flight_id) ON DELETE CASCADE,
    seat_number VARCHAR(10) NOT NULL,
    seat_class VARCHAR(20) NOT NULL,
    extra_fee NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    seat_row INT NOT NULL,
    seat_col INT NOT NULL,
    seat_status VARCHAR(20) NOT NULL DEFAULT 'Available',
    locked_until TIMESTAMP,
    locked_by VARCHAR(60),
    UNIQUE (flight_id, seat_number)
);

CREATE TABLE bookings (
    reservation_id SERIAL PRIMARY KEY,
    pnr_code VARCHAR(12) NOT NULL UNIQUE,
    booking_date TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    review_deadline TIMESTAMP NOT NULL,
    reservation_status VARCHAR(30) NOT NULL DEFAULT 'Pending Approval',
    ticket_status VARCHAR(30) NOT NULL DEFAULT 'Pending / Processing',
    rejection_reason TEXT,
    approved_by VARCHAR(60),
    approved_at TIMESTAMP,
    username VARCHAR(60) NOT NULL REFERENCES clients(username),
    flight_id INT NOT NULL REFERENCES flights(flight_id),
    return_flight_id INT REFERENCES flights(flight_id),
    is_round_trip BOOLEAN NOT NULL DEFAULT FALSE,
    base_amount NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    seat_upgrade_fees NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    child_discount NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    senior_discount NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    pwd_discount NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    taxes NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    fees NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    promo_discount NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    total_amount NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    payment_method VARCHAR(40) NOT NULL,
    payment_reference VARCHAR(50) NOT NULL,
    payment_status VARCHAR(30) NOT NULL DEFAULT 'Pending Verification',
    receipt_number VARCHAR(40) NOT NULL UNIQUE,
    receipt_pdf_path TEXT,
    paid_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE booking_passengers (
    passenger_id SERIAL PRIMARY KEY,
    reservation_id INT NOT NULL REFERENCES bookings(reservation_id) ON DELETE CASCADE,
    passenger_type VARCHAR(30) NOT NULL,
    first_name VARCHAR(80) NOT NULL,
    middle_name VARCHAR(80),
    last_name VARCHAR(80) NOT NULL,
    date_of_birth DATE NOT NULL,
    gender VARCHAR(20) NOT NULL,
    nationality VARCHAR(60) NOT NULL,
    document_type VARCHAR(40) NOT NULL,
    document_number VARCHAR(50) NOT NULL,
    is_senior_citizen BOOLEAN NOT NULL DEFAULT FALSE,
    senior_id_number VARCHAR(40),
    is_pwd BOOLEAN NOT NULL DEFAULT FALSE,
    pwd_id_number VARCHAR(40),
    seat_id INT REFERENCES flight_seats(seat_id),
    ticket_number VARCHAR(40),
    ticket_pdf_path TEXT,
    applied_discount_amount NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    applied_discount_label VARCHAR(80) NOT NULL DEFAULT 'None'
);

CREATE TABLE booking_reserved_seats (
    id SERIAL PRIMARY KEY,
    reservation_id INT NOT NULL REFERENCES bookings(reservation_id) ON DELETE CASCADE,
    seat_id INT NOT NULL REFERENCES flight_seats(seat_id),
    UNIQUE (reservation_id, seat_id)
);

CREATE TABLE aircraft (
    aircraft_id SERIAL PRIMARY KEY,
    aircraft_code VARCHAR(20) NOT NULL UNIQUE,
    model VARCHAR(100) NOT NULL,
    total_seats INTEGER NOT NULL CHECK (total_seats >= 100 AND total_seats <= 250)
);