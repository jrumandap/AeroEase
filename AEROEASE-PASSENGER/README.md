# AeroEase Passenger

C++/CLI WinForms client for the AeroEase flight reservation system (`aeroease_passenger` on MariaDB).

## Requirements

- Visual Studio 2022+ with **Desktop development with C++** and **.NET Framework 4.8**
- MariaDB / MySQL (ODBC), database `aeroease_passenger`
- Build **AeroEase.QuestReports** first (MSBuild copies output to `lib/QuestReports` for the main app)

## Build

Open `AeroEase.sln`, choose **Debug | x64**, build solution. Run:

`bin\Debug\AeroEase.exe`

