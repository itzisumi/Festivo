CREATE DATABASE IF NOT EXISTS AccessControlServicedb;
CREATE DATABASE IF NOT EXISTS TicketServicedb;
CREATE DATABASE IF NOT EXISTS OrchestratorServicedb;

CREATE USER IF NOT EXISTS 'AccessControl'@'%' IDENTIFIED BY 'AccessControl';
CREATE USER IF NOT EXISTS 'Ticket'@'%' IDENTIFIED BY 'Ticket';
CREATE USER IF NOT EXISTS 'Orchestrator'@'%' IDENTIFIED BY 'Orchestrator';

GRANT ALL PRIVILEGES ON AccessControlServicedb.* TO 'AccessControl'@'%';
GRANT ALL PRIVILEGES ON TicketServicedb.* TO 'Ticket'@'%';
GRANT ALL PRIVILEGES ON OrchestratorServicedb.* TO 'Orchestrator'@'%';



FLUSH PRIVILEGES;
