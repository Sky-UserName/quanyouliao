CREATE DATABASE IF NOT EXISTS quanyouliao
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_0900_ai_ci;

CREATE USER IF NOT EXISTS 'quanyouliao'@'localhost' IDENTIFIED BY 'change-this-local-password';
GRANT ALL PRIVILEGES ON quanyouliao.* TO 'quanyouliao'@'localhost';
FLUSH PRIVILEGES;
