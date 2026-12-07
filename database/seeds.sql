
INSERT INTO admins (
    first_name, middle_name, last_name, username, email, contact_number, password, role
)
VALUES
    ('Admin', NULL, 'AeroEase', 'admin', 'admin@aeroease.ph', '+639170000001', '123', 'admin')
ON CONFLICT (username) DO NOTHING;

INSERT INTO clients (
    first_name, middle_name, last_name, username, email, contact_number,
    password, role, gender, nationality, document_type, document_number, date_of_birth
)
VALUES
    ('Ash', NULL, 'Mangabat', 'passenger', 'passenger@aeroease.ph', '+639171234567', '123', 'client', 'Male', 'Filipino', 'Passport', 'P1234567', '2002-01-15')
ON CONFLICT (username) DO NOTHING;

INSERT INTO airports (airport_code, city, airport_name)
VALUES
    ('MNL', 'Manila', 'Ninoy Aquino Intl'),
    ('MPH', 'Boracay', 'Godofredo P. Ramos (Caticlan)'),
    ('CEB', 'Cebu', 'Mactan-Cebu Intl'),
    ('DVO', 'Davao', 'Francisco Bangoy Intl'),
    ('ILO', 'Iloilo', 'Iloilo Intl'),
    ('TPE', 'Taipei', 'Taoyuan Intl'),
    ('SIN', 'Singapore', 'Changi'),
    ('HKG', 'Hong Kong', 'Hong Kong Intl')
ON CONFLICT (airport_code) DO NOTHING;

INSERT INTO flights (
    flight_number, airline, origin_code, destination_code,
    departure_time, arrival_time, base_fare, aircraft, status
)
VALUES
    ('AE107', 'AeroEase Airlines', 'MNL', 'MPH', CURRENT_DATE + INTERVAL '1 day 07:00:00', CURRENT_DATE + INTERVAL '1 day 08:05:00', 2450.00, 'Airbus A320', 'Scheduled'),
    ('AE114', 'AeroEase Airlines', 'MNL', 'MPH', CURRENT_DATE + INTERVAL '2 days 11:00:00', CURRENT_DATE + INTERVAL '2 days 12:05:00', 2650.00, 'Airbus A320', 'Scheduled'),
    ('AE121', 'AeroEase Airlines', 'MPH', 'MNL', CURRENT_DATE + INTERVAL '3 days 15:00:00', CURRENT_DATE + INTERVAL '3 days 16:05:00', 2500.00, 'Airbus A320', 'Scheduled'),
    ('AE128', 'AeroEase Airlines', 'MNL', 'CEB', CURRENT_DATE + INTERVAL '1 day 06:00:00', CURRENT_DATE + INTERVAL '1 day 07:20:00', 2500.00, 'Airbus A320', 'Scheduled'),
    ('AE135', 'AeroEase Airlines', 'MNL', 'CEB', CURRENT_DATE + INTERVAL '2 days 14:00:00', CURRENT_DATE + INTERVAL '2 days 15:20:00', 2300.00, 'Airbus A320', 'Scheduled'),
    ('AE142', 'AeroEase Airlines', 'CEB', 'MNL', CURRENT_DATE + INTERVAL '2 days 09:00:00', CURRENT_DATE + INTERVAL '2 days 10:20:00', 2400.00, 'Airbus A320', 'Scheduled'),
    ('AE149', 'AeroEase Airlines', 'MNL', 'DVO', CURRENT_DATE + INTERVAL '1 day 08:00:00', CURRENT_DATE + INTERVAL '1 day 10:00:00', 3200.00, 'Airbus A321', 'Scheduled'),
    ('AE156', 'AeroEase Airlines', 'MNL', 'ILO', CURRENT_DATE + INTERVAL '3 days 07:00:00', CURRENT_DATE + INTERVAL '3 days 08:10:00', 2100.00, 'ATR 72', 'Scheduled'),
    ('AE163', 'AeroEase Airlines', 'MNL', 'TPE', CURRENT_DATE + INTERVAL '4 days 10:00:00', CURRENT_DATE + INTERVAL '4 days 12:15:00', 7800.00, 'Airbus A330', 'Scheduled'),
    ('AE170', 'AeroEase Airlines', 'MNL', 'SIN', CURRENT_DATE + INTERVAL '5 days 13:00:00', CURRENT_DATE + INTERVAL '5 days 16:45:00', 9500.00, 'Airbus A330', 'Scheduled'),
    ('AE177', 'AeroEase Airlines', 'MNL', 'HKG', CURRENT_DATE + INTERVAL '6 days 16:00:00', CURRENT_DATE + INTERVAL '6 days 18:10:00', 8200.00, 'Airbus A321', 'Scheduled')
ON CONFLICT (flight_number) DO NOTHING;

INSERT INTO flight_seats (
    flight_id, seat_number, seat_class, extra_fee, seat_row, seat_col, seat_status
)
SELECT
    f.flight_id,
    LPAD(r.row_num::TEXT, 2, '0') || c.col_letter,
    CASE
        WHEN r.row_num <= 2 THEN 'VIP'
        WHEN r.row_num <= 5 THEN 'Preferred'
        ELSE 'Standard'
    END,
    CASE
        WHEN r.row_num <= 2 THEN 600.00
        WHEN r.row_num <= 5 THEN 250.00
        ELSE 0.00
    END,
    r.row_num,
    c.col_idx,
    CASE
        WHEN ((f.flight_id * 37 + r.row_num * 11 + c.col_idx * 7) % 5) = 0 THEN 'Booked'
        ELSE 'Available'
    END
FROM flights f
CROSS JOIN generate_series(1, 20) AS r(row_num)
CROSS JOIN (
    VALUES
        ('A', 0),
        ('B', 1),
        ('C', 2),
        ('D', 3),
        ('E', 4),
        ('F', 5)
) AS c(col_letter, col_idx)
ON CONFLICT (flight_id, seat_number) DO NOTHING;