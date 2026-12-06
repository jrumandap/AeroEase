-- Run this after creating the tables in aeroease_db

TRUNCATE TABLE booking_passengers RESTART IDENTITY;
TRUNCATE TABLE bookings RESTART IDENTITY;
TRUNCATE TABLE seats RESTART IDENTITY;
TRUNCATE TABLE flights RESTART IDENTITY;
TRUNCATE TABLE passenger_profiles RESTART IDENTITY;
TRUNCATE TABLE airports RESTART IDENTITY;
TRUNCATE TABLE famous_places RESTART IDENTITY;
TRUNCATE TABLE clients RESTART IDENTITY;
TRUNCATE TABLE admins RESTART IDENTITY;

-- 1. Admins
INSERT INTO admins (first_name, last_name, username, email, contact_number, password, admin_level, is_active)
VALUES
    ('Ashlley', 'Mangabat', 'Ash', 'ash.admin@aeroease.local', '09170000001', 'Ash123', 'Super Administrator', TRUE),
    ('Jay-R', 'Umandap', 'JRU', 'jrumandap.admin@aeroease.local', '09171234567', 'JRU123', 'Operations Admin', TRUE)
ON CONFLICT (username) DO NOTHING;

-- 2. Clients (Passengers / Customers)
INSERT INTO clients (first_name, last_name, username, email, contact_number, password, account_status)
VALUES
    ('Juan', 'Dela Cruz', 'juandc', 'juan.delacruz@example.com', '09181112233', 'Pass123', 'Active'),
    ('Maria', 'Santos', 'mariasantos', 'maria.santos@example.com', '09192223344', 'Pass123', 'Active'),
    ('Carlos', 'Reyes', 'carlosreyes', 'carlos.reyes@example.com', '09203334455', 'Pass123', 'Active')
ON CONFLICT (username) DO NOTHING;

-- 3. Passenger Profiles (linked to clients)
INSERT INTO passenger_profiles (
    client_id, username, first_name, last_name, email, phone,
    nationality, document_type, document_number, date_of_birth
)
SELECT
    c.client_id,
    c.username,
    c.first_name,
    c.last_name,
    c.email,
    c.contact_number,
    'Filipino',
    'Passport',
    CASE c.username
        WHEN 'juandc' THEN 'P1234567A'
        WHEN 'mariasantos' THEN 'P2345678B'
        WHEN 'carlosreyes' THEN 'P3456789C'
    END,
    CASE c.username
        WHEN 'juandc' THEN DATE '1998-05-14'
        WHEN 'mariasantos' THEN DATE '2000-09-22'
        WHEN 'carlosreyes' THEN DATE '1995-12-03'
    END
FROM clients c
WHERE c.username IN ('juandc', 'mariasantos', 'carlosreyes')
ON CONFLICT (username) DO NOTHING;

-- 4. Airports
INSERT INTO airports (code, city, name)
VALUES
    ('MNL', 'Manila', 'Ninoy Aquino International Airport'),
    ('CEB', 'Cebu', 'Mactan-Cebu International Airport'),
    ('DVO', 'Davao', 'Francisco Bangoy International Airport'),
    ('ILO', 'Iloilo', 'Iloilo International Airport'),
    ('CRK', 'Clark', 'Clark International Airport'),
    ('PPS', 'Puerto Princesa', 'Puerto Princesa International Airport')
ON CONFLICT (code) DO NOTHING;

-- 5. Flights
INSERT INTO flights (
    flight_number, origin_code, destination_code, departure, arrival,
    base_fare, aircraft, status, created_by_admin
)
VALUES
    ('AE-101', 'MNL', 'CEB', '2026-12-15 08:00:00', '2026-12-15 09:30:00', 2850.00, 'Airbus A320neo', 'Scheduled', 1),
    ('AE-202', 'MNL', 'DVO', '2026-12-16 10:15:00', '2026-12-16 12:15:00', 3600.00, 'Airbus A321', 'Scheduled', 1),
    ('AE-303', 'CEB', 'ILO', '2026-12-17 13:00:00', '2026-12-17 14:00:00', 2150.00, 'ATR 72-600', 'Scheduled', 2),
    ('AE-404', 'CRK', 'PPS', '2026-12-18 06:45:00', '2026-12-18 08:15:00', 2950.00, 'Airbus A320', 'Scheduled', 2)
ON CONFLICT (flight_number) DO NOTHING;

-- 6. Seats for each flight (VIP rows 1-2 + Economy rows 3-6, 4 seats per row)
INSERT INTO seats (flight_id, seat_number, seat_class, room, row_num, col_num, seat_status)
SELECT
    f.flight_id,
    r.row_num::TEXT || c.col_letter AS seat_number,
    CASE WHEN r.row_num <= 2 THEN 'VIP' ELSE 'Economy' END AS seat_class,
    CASE WHEN r.row_num <= 2 THEN r.row_num ELSE 0 END AS room,
    r.row_num,
    c.col_num,
    'Available'
FROM flights f
CROSS JOIN generate_series(1, 6) AS r(row_num)
CROSS JOIN (
    VALUES (1, 'A'), (2, 'B'), (3, 'C'), (4, 'D')
) AS c(col_num, col_letter)
WHERE f.flight_number IN ('AE-101', 'AE-202', 'AE-303', 'AE-404')
ON CONFLICT (flight_id, seat_number) DO NOTHING;

-- 7. Sample Confirmed Booking + Passenger + Seat Update
WITH target_flight AS (
    SELECT flight_id, base_fare FROM flights WHERE flight_number = 'AE-101'
),
target_client AS (
    SELECT client_id, username, first_name, last_name FROM clients WHERE username = 'juandc'
),
inserted_booking AS (
    INSERT INTO bookings (
        pnr_code, reservation_status, client_id, username, flight_id,
        is_vip_room_booking, vip_room_number, base_amount, child_discount,
        taxes, fees, promo_discount, total_amount, payment_method,
        payment_reference, payment_status, receipt_number
    )
    SELECT
        'PNR101A',
        'Confirmed',
        tc.client_id,
        tc.username,
        tf.flight_id,
        FALSE,
        0,
        tf.base_fare,
        0.00,
        342.00,
        150.00,
        0.00,
        tf.base_fare + 342.00 + 150.00,
        'GCash',
        'GCSH-20261215-001',
        'Paid',
        'RCPT-2026-10001'
    FROM target_flight tf
    CROSS JOIN target_client tc
    ON CONFLICT (pnr_code) DO NOTHING
    RETURNING reservation_id, flight_id
),
target_seat AS (
    SELECT s.seat_id, s.flight_id
    FROM seats s
    JOIN target_flight tf ON s.flight_id = tf.flight_id
    WHERE s.seat_number = '3A'
),
inserted_passenger AS (
    INSERT INTO booking_passengers (
        reservation_id, seat_id, passenger_type, first_name, last_name,
        date_of_birth, nationality, document_type, document_number, ticket_number
    )
    SELECT
        ib.reservation_id,
        ts.seat_id,
        'Adult',
        tc.first_name,
        tc.last_name,
        DATE '1998-05-14',
        'Filipino',
        'Passport',
        'P1234567A',
        'TKT-AE101-0001'
    FROM inserted_booking ib
    CROSS JOIN target_client tc
    LEFT JOIN target_seat ts ON TRUE
    ON CONFLICT (ticket_number) DO NOTHING
)
UPDATE seats
SET seat_status = 'Booked'
WHERE seat_id IN (SELECT seat_id FROM target_seat);

-- 8. Famous Places
INSERT INTO famous_places (
    place_number, name, location, tagline, description,
    best_time_to_visit, top_activities, highlights, travel_tips,
    getting_there, budget_level, image_path
)
VALUES
    (
        1,
        'Boracay Island',
        'Malay, Aklan',
        'Powder-white sand and crystal-clear turquoise waters',
        'A world-renowned island destination famous for White Beach, vibrant sunsets, and water sports.',
        'December to May (Amihan / dry season)',
        'Swimming, parasailing, island hopping, sunset sailing',
        'White Beach Station 1–3, Willy''s Rock, Puka Shell Beach',
        'Book Caticlan transfers early and carry cash for small stalls',
        'Fly to Caticlan (MPH) or Kalibo (KLO), then take a boat transfer',
        'Mid-range to Luxury',
        'Images/boracay.jpg'
    ),
    (
        2,
        'El Nido',
        'Palawan',
        'Dramatic limestone cliffs and hidden lagoons',
        'A coastal paradise known for karst formations, emerald lagoons, and island-hopping tours.',
        'January to May',
        'Tour A/C island hopping, kayaking, snorkeling, cliff viewpoints',
        'Big Lagoon, Small Lagoon, Nacpan Beach',
        'Pack reef-safe sunscreen and dry bags for boat tours',
        'Direct flight to El Nido (ENI) or van/flight via Puerto Princesa (PPS)',
        'Budget to Mid-range',
        'Images/elnido.jpg'
    ),
    (
        3,
        'Siargao Island',
        'Surigao del Norte',
        'Surf capital of the Philippines and palm-lined roads',
        'Known for Cloud 9 surf breaks, lagoon excursions, laid-back cafes, and scenic coastal drives.',
        'March to October (peak surf around August–November)',
        'Surfing, Sugba Lagoon, Sohoton Cove, scooter touring',
        'Cloud 9 Boardwalk, Maasin River, Pacifico',
        'Wear a helmet when riding scooters and check tide schedules',
        'Fly into Sayak Airport (IAO) and transfer by van or tricycle',
        'Budget to Mid-range',
        'Images/siargao.jpg'
    )
ON CONFLICT (place_number) DO NOTHING;