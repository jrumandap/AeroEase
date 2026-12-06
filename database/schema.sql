-- Run this inside your target database (e.g., aeroease_db) in pgAdmin 4 Query Tool

CREATE TABLE IF NOT EXISTS clients (
    client_id       SERIAL PRIMARY KEY,
    first_name      VARCHAR(100) NOT NULL,
    last_name       VARCHAR(100) NOT NULL,
    username        VARCHAR(60)  NOT NULL UNIQUE,
    email           VARCHAR(150) NOT NULL UNIQUE,
    contact_number  VARCHAR(25),
    password        VARCHAR(255) NOT NULL,
    account_status  VARCHAR(20)  NOT NULL DEFAULT 'Active'
                    CHECK (account_status IN ('Active', 'Inactive', 'Suspended')),
    created_at      TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS admins (
    admin_id        SERIAL PRIMARY KEY,
    first_name      VARCHAR(100) NOT NULL,
    last_name       VARCHAR(100) NOT NULL,
    username        VARCHAR(60)  NOT NULL UNIQUE,
    email           VARCHAR(150) NOT NULL UNIQUE,
    contact_number  VARCHAR(25),
    password        VARCHAR(255) NOT NULL,
    admin_level     VARCHAR(30)  NOT NULL DEFAULT 'Administrator',
    is_active       BOOLEAN      NOT NULL DEFAULT TRUE,
    created_at      TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS passenger_profiles (
    profile_id       SERIAL PRIMARY KEY,
    client_id        INTEGER      NOT NULL UNIQUE REFERENCES clients(client_id) ON DELETE CASCADE,
    username         VARCHAR(60)  NOT NULL UNIQUE REFERENCES clients(username) ON UPDATE CASCADE ON DELETE CASCADE,
    first_name       VARCHAR(100) NOT NULL,
    last_name        VARCHAR(100) NOT NULL,
    email            VARCHAR(150),
    phone            VARCHAR(25),
    nationality      VARCHAR(80)  NOT NULL DEFAULT 'Filipino',
    document_type    VARCHAR(50)  NOT NULL DEFAULT 'Passport',
    document_number  VARCHAR(60)  NOT NULL,
    date_of_birth    DATE         NOT NULL,
    updated_at       TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS airports (
    airport_id  SERIAL PRIMARY KEY,
    code        VARCHAR(10)  NOT NULL UNIQUE,
    city        VARCHAR(100) NOT NULL,
    name        VARCHAR(150) NOT NULL
);

CREATE TABLE IF NOT EXISTS flights (
    flight_id        SERIAL PRIMARY KEY,
    flight_number    VARCHAR(20)    NOT NULL UNIQUE,
    origin_code      VARCHAR(10)    NOT NULL REFERENCES airports(code) ON UPDATE CASCADE,
    destination_code VARCHAR(10)    NOT NULL REFERENCES airports(code) ON UPDATE CASCADE,
    departure        TIMESTAMP      NOT NULL,
    arrival          TIMESTAMP      NOT NULL,
    base_fare        NUMERIC(12, 2) NOT NULL CHECK (base_fare >= 0),
    aircraft         VARCHAR(80)    NOT NULL,
    status           VARCHAR(20)    NOT NULL DEFAULT 'Scheduled'
                     CHECK (status IN ('Scheduled', 'Boarding', 'Delayed', 'Cancelled')),
    created_by_admin INTEGER        REFERENCES admins(admin_id) ON DELETE SET NULL,
    created_at       TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT chk_different_airports CHECK (origin_code <> destination_code),
    CONSTRAINT chk_arrival_after_departure CHECK (arrival > departure)
);

CREATE TABLE IF NOT EXISTS seats (
    seat_id      SERIAL PRIMARY KEY,
    flight_id    INTEGER     NOT NULL REFERENCES flights(flight_id) ON DELETE CASCADE,
    seat_number  VARCHAR(15) NOT NULL,
    seat_class   VARCHAR(20) NOT NULL CHECK (seat_class IN ('VIP', 'Economy')),
    room         INTEGER     NOT NULL DEFAULT 0,
    row_num      INTEGER     NOT NULL DEFAULT 0,
    col_num      INTEGER     NOT NULL DEFAULT 0,
    seat_status  VARCHAR(20) NOT NULL DEFAULT 'Available'
                 CHECK (seat_status IN ('Available', 'Locked', 'Booked')),
    locked_by    VARCHAR(60) REFERENCES clients(username) ON UPDATE CASCADE ON DELETE SET NULL,
    locked_until TIMESTAMP,
    CONSTRAINT uq_flight_seat UNIQUE (flight_id, seat_number)
);

CREATE TABLE IF NOT EXISTS bookings (
    reservation_id      SERIAL PRIMARY KEY,
    pnr_code            VARCHAR(12)    NOT NULL UNIQUE,
    booking_date        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    reservation_status  VARCHAR(20)    NOT NULL DEFAULT 'Confirmed'
                        CHECK (reservation_status IN ('Confirmed', 'Cancelled')),
    client_id           INTEGER        NOT NULL REFERENCES clients(client_id),
    username            VARCHAR(60)    NOT NULL REFERENCES clients(username) ON UPDATE CASCADE,
    flight_id           INTEGER        NOT NULL REFERENCES flights(flight_id),
    is_vip_room_booking BOOLEAN        NOT NULL DEFAULT FALSE,
    vip_room_number     INTEGER        NOT NULL DEFAULT 0,
    base_amount         NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    child_discount      NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    taxes               NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    fees                NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    promo_discount      NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    total_amount        NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    payment_method      VARCHAR(40)    NOT NULL,
    payment_reference   VARCHAR(100),
    payment_status      VARCHAR(20)    NOT NULL DEFAULT 'Paid'
                        CHECK (payment_status IN ('Pending', 'Paid', 'Refunded')),
    receipt_number      VARCHAR(30)    NOT NULL UNIQUE,
    paid_at             TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_by_admin    INTEGER        REFERENCES admins(admin_id) ON DELETE SET NULL
);

CREATE TABLE IF NOT EXISTS booking_passengers (
    booking_passenger_id SERIAL PRIMARY KEY,
    reservation_id       INTEGER     NOT NULL REFERENCES bookings(reservation_id) ON DELETE CASCADE,
    seat_id              INTEGER     REFERENCES seats(seat_id) ON DELETE SET NULL,
    passenger_type       VARCHAR(20) NOT NULL CHECK (passenger_type IN ('Adult', 'Child')),
    first_name           VARCHAR(100) NOT NULL,
    last_name            VARCHAR(100) NOT NULL,
    date_of_birth        DATE         NOT NULL,
    nationality          VARCHAR(80)  NOT NULL,
    document_type        VARCHAR(50)  NOT NULL,
    document_number      VARCHAR(60)  NOT NULL,
    ticket_number        VARCHAR(30)  NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS famous_places (
    place_id           SERIAL PRIMARY KEY,
    place_number       INTEGER      NOT NULL UNIQUE,
    name               VARCHAR(120) NOT NULL UNIQUE,
    location           VARCHAR(120) NOT NULL,
    tagline            VARCHAR(120) NOT NULL,
    description        TEXT         NOT NULL,
    best_time_to_visit VARCHAR(150),
    top_activities     TEXT,
    highlights         TEXT,
    travel_tips        TEXT,
    getting_there      TEXT,
    budget_level       VARCHAR(150),
    image_path         VARCHAR(255)
);

CREATE INDEX IF NOT EXISTS idx_clients_username ON clients (username);
CREATE INDEX IF NOT EXISTS idx_admins_username ON admins (username);
CREATE INDEX IF NOT EXISTS idx_flights_origin_dest_dep ON flights (origin_code, destination_code, departure);
CREATE INDEX IF NOT EXISTS idx_seats_flight_status ON seats (flight_id, seat_status);
CREATE INDEX IF NOT EXISTS idx_bookings_client_id ON bookings (client_id);
CREATE INDEX IF NOT EXISTS idx_booking_passengers_reservation ON booking_passengers (reservation_id);