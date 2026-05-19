CREATE DATABASE IF NOT EXISTS whocall_tw CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE whocall_tw;

CREATE TABLE IF NOT EXISTS phone_numbers (
    id          INT AUTO_INCREMENT PRIMARY KEY,
    phone       VARCHAR(20)  NOT NULL UNIQUE,
    risk_level  TINYINT      NOT NULL DEFAULT 0 COMMENT '0=未知 1=安全 2=行銷 3=騷擾 4=詐騙',
    report_count    INT      NOT NULL DEFAULT 0,
    scam_count      INT      NOT NULL DEFAULT 0,
    marketing_count INT      NOT NULL DEFAULT 0,
    harass_count    INT      NOT NULL DEFAULT 0,
    safe_count      INT      NOT NULL DEFAULT 0,
    first_reported_at DATETIME NULL,
    last_reported_at  DATETIME NULL,
    created_at  DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at  DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS reports (
    id          INT AUTO_INCREMENT PRIMARY KEY,
    phone_id    INT          NOT NULL,
    report_type ENUM('scam','marketing','harass','safe') NOT NULL,
    description TEXT         NULL,
    ip_hash     VARCHAR(64)  NULL,
    created_at  DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (phone_id) REFERENCES phone_numbers(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE INDEX IF NOT EXISTS idx_phone        ON phone_numbers(phone);
CREATE INDEX IF NOT EXISTS idx_risk         ON phone_numbers(risk_level);
CREATE INDEX IF NOT EXISTS idx_reports      ON phone_numbers(report_count DESC);
CREATE INDEX IF NOT EXISTS idx_rpt_phone    ON reports(phone_id);
CREATE INDEX IF NOT EXISTS idx_rpt_ip       ON reports(phone_id, ip_hash, created_at);
