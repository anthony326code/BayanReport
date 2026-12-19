-- =====================================================
-- BayanReport database  (MySQL / MariaDB)
-- Import this file in phpMyAdmin (Import tab) or run:
--   mysql -u root -p < database.sql
-- =====================================================
CREATE DATABASE IF NOT EXISTS bayanreport
  CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE bayanreport;

SET FOREIGN_KEY_CHECKS = 0;
DROP TABLE IF EXISTS report_updates;
DROP TABLE IF EXISTS reports;
DROP TABLE IF EXISTS issues;
DROP TABLE IF EXISTS problem_types;
DROP TABLE IF EXISTS users;
DROP TABLE IF EXISTS barangays;
SET FOREIGN_KEY_CHECKS = 1;

-- 1. The 14 barangays of Liloan
CREATE TABLE barangays (
  barangay_id INT AUTO_INCREMENT PRIMARY KEY,
  name        VARCHAR(60) NOT NULL UNIQUE
) ENGINE=InnoDB;

-- 2. Problem types: Streetlight, Pothole / Road Damage, Drainage
CREATE TABLE problem_types (
  type_id INT AUTO_INCREMENT PRIMARY KEY,
  name    VARCHAR(60) NOT NULL UNIQUE
) ENGINE=InnoDB;

-- 3. Specific issues under each problem type
CREATE TABLE issues (
  issue_id INT AUTO_INCREMENT PRIMARY KEY,
  type_id  INT NOT NULL,
  name     VARCHAR(100) NOT NULL,
  CONSTRAINT fk_issue_type FOREIGN KEY (type_id) REFERENCES problem_types(type_id)
) ENGINE=InnoDB;

-- 4. Users: residents (log in with email) and barangay officials (log in with username)
CREATE TABLE users (
  user_id       INT AUTO_INCREMENT PRIMARY KEY,
  role          ENUM('resident','official') NOT NULL,
  full_name     VARCHAR(100) NOT NULL,
  email         VARCHAR(120) NULL UNIQUE,
  username      VARCHAR(50)  NULL UNIQUE,
  mobile        VARCHAR(20)  NULL,
  password_hash VARCHAR(255) NOT NULL,
  barangay_id   INT NULL,                    -- only officials have one
  created_at    TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_user_barangay FOREIGN KEY (barangay_id) REFERENCES barangays(barangay_id)
) ENGINE=InnoDB;

-- 5. Reports: each tied to one resident, barangay, issue and status
CREATE TABLE reports (
  report_id    INT AUTO_INCREMENT PRIMARY KEY,
  reference_no VARCHAR(12) NULL UNIQUE,      -- e.g. BR-0001
  user_id      INT NOT NULL,
  barangay_id  INT NOT NULL,
  issue_id     INT NOT NULL,
  location     VARCHAR(200) NOT NULL,
  description  TEXT NOT NULL,
  photo        VARCHAR(255) NOT NULL,
  status       ENUM('Pending','In Progress','Fixed') NOT NULL DEFAULT 'Pending',
  created_at   TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
  updated_at   TIMESTAMP DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  CONSTRAINT fk_report_user     FOREIGN KEY (user_id)     REFERENCES users(user_id),
  CONSTRAINT fk_report_barangay FOREIGN KEY (barangay_id) REFERENCES barangays(barangay_id),
  CONSTRAINT fk_report_issue    FOREIGN KEY (issue_id)    REFERENCES issues(issue_id),
  INDEX idx_report_barangay_status (barangay_id, status)
) ENGINE=InnoDB;

-- 6. Update history: one row every time an official saves a status update
CREATE TABLE report_updates (
  update_id   INT AUTO_INCREMENT PRIMARY KEY,
  report_id   INT NOT NULL,
  official_id INT NOT NULL,
  status      ENUM('Pending','In Progress','Fixed') NOT NULL,
  remark      VARCHAR(255) NULL,
  created_at  TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_update_report   FOREIGN KEY (report_id)   REFERENCES reports(report_id) ON DELETE CASCADE,
  CONSTRAINT fk_update_official FOREIGN KEY (official_id) REFERENCES users(user_id)
) ENGINE=InnoDB;

-- ---------- Seed data ----------
INSERT INTO barangays (name) VALUES
 ('Cabadiangan'),('Calero'),('Catarman'),('Cotcot'),('Jubay'),('Lataban'),('Mulao'),
 ('Poblacion'),('San Roque'),('San Vicente'),('Santa Cruz'),('Tabla'),('Tayud'),('Yati');

INSERT INTO problem_types (name) VALUES ('Streetlight'),('Pothole / Road Damage'),('Drainage');

INSERT INTO issues (type_id, name) VALUES
 (1,'Light is not working'),
 (1,'Light is flickering'),
 (1,'No streetlight in the area (dark stretch)'),
 (2,'Pothole on the road'),
 (2,'Cracked or broken pavement'),
 (2,'Road is sinking'),
 (3,'Clogged drain or canal'),
 (3,'Flooding spot'),
 (3,'Broken or missing drain cover');
