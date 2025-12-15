-- Create database if missing
IF DB_ID('Restaurant') IS NULL
BEGIN
    CREATE DATABASE Restaurant;
END
GO

USE Restaurant;
GO

-- Create server login and database user (change password before running if you want)
IF NOT EXISTS (SELECT * FROM sys.server_principals WHERE name = 'posapp')
BEGIN
    CREATE LOGIN posapp WITH PASSWORD = 'StrongApp#2025';
END
GO

IF NOT EXISTS (SELECT * FROM sys.database_principals WHERE name = 'posapp')
BEGIN
    CREATE USER posapp FOR LOGIN posapp;
    EXEC sp_addrolemember 'db_datareader', 'posapp';
    EXEC sp_addrolemember 'db_datawriter', 'posapp';
END
GO

-- ------------------------
-- Tables (in dependency order)
-- ------------------------

-- tables_restaurant
IF OBJECT_ID('dbo.tables_restaurant', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.tables_restaurant
    (
        id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        numero INT NOT NULL CONSTRAINT UQ_tables_restaurant_numero UNIQUE,
        statut VARCHAR(10) NOT NULL CONSTRAINT CHK_tables_restaurant_statut CHECK (statut IN ('libre','occupee')) DEFAULT 'libre'
    );
END
GO

-- utilisateurs
IF OBJECT_ID('dbo.utilisateurs', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.utilisateurs
    (
        id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        nom VARCHAR(100) NOT NULL,
        mot_de_passe VARCHAR(255) NOT NULL,
        role VARCHAR(10) NOT NULL CONSTRAINT CHK_utilisateurs_role CHECK (role IN ('admin','caissier')) DEFAULT 'caissier',
        created_at DATETIME DEFAULT CURRENT_TIMESTAMP
    );
END
GO

-- produits
IF OBJECT_ID('dbo.produits', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.produits
    (
        id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        nom VARCHAR(150) NOT NULL,
        prix DECIMAL(10,2) NOT NULL
    );
END
GO

-- commandes
IF OBJECT_ID('dbo.commandes', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.commandes
    (
        id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        table_id INT NOT NULL,
        utilisateur_id INT NOT NULL,
        date DATETIME DEFAULT CURRENT_TIMESTAMP,
        total DECIMAL(10,2) NOT NULL DEFAULT 0.00,
        CONSTRAINT FK_commandes_tables FOREIGN KEY (table_id) REFERENCES dbo.tables_restaurant(id) ON UPDATE CASCADE,
        CONSTRAINT FK_commandes_utilisateurs FOREIGN KEY (utilisateur_id) REFERENCES dbo.utilisateurs(id) ON UPDATE CASCADE
    );
END
GO

-- commande_details
IF OBJECT_ID('dbo.commande_details', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.commande_details
    (
        id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        commande_id INT NOT NULL,
        produit_id INT NOT NULL,
        quantite INT NOT NULL DEFAULT 1,
        prix DECIMAL(10,2) NOT NULL,
        CONSTRAINT FK_commande_details_commande FOREIGN KEY (commande_id) REFERENCES dbo.commandes(id) ON DELETE CASCADE,
        CONSTRAINT FK_commande_details_produit FOREIGN KEY (produit_id) REFERENCES dbo.produits(id)
    );
END
GO

-- paiements
IF OBJECT_ID('dbo.paiements', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.paiements
    (
        id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        commande_id INT NOT NULL,
        montant DECIMAL(10,2) NOT NULL,
        methode VARCHAR(10) NOT NULL DEFAULT 'espece' CONSTRAINT CHK_paiements_methode CHECK (methode IN ('espece','carte','mobile','autre')),
        date DATETIME DEFAULT CURRENT_TIMESTAMP,
        CONSTRAINT FK_paiements_commande FOREIGN KEY (commande_id) REFERENCES dbo.commandes(id) ON DELETE CASCADE
    );
END
GO

-- caisse
IF OBJECT_ID('dbo.caisse', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.caisse
    (
        id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [date] DATE NOT NULL,
        ouverture DECIMAL(10,2) NOT NULL,
        fermeture DECIMAL(10,2) NULL,
        revenu DECIMAL(10,2) NULL,
        ecart DECIMAL(10,2) NULL
    );
END
GO

-- ------------------------
-- Insert sample data (preserve original ids)
-- ------------------------

BEGIN TRANSACTION;
-- produits
SET IDENTITY_INSERT dbo.produits ON;
INSERT INTO dbo.produits (id, nom, prix) VALUES
(1, N'Pizza Margherita', 700.00),
(2, N'Pizza 4 Fromages', 850.00),
(3, N'Coca-Cola 33cl', 150.00);
SET IDENTITY_INSERT dbo.produits OFF;

-- tables_restaurant
SET IDENTITY_INSERT dbo.tables_restaurant ON;
INSERT INTO dbo.tables_restaurant (id, numero, statut) VALUES
(1, 1, 'occupee'),
(2, 2, 'libre'),
(3, 3, 'libre'),
(4, 4, 'occupee'),
(6, 5, 'libre');
SET IDENTITY_INSERT dbo.tables_restaurant OFF;

-- utilisateurs
SET IDENTITY_INSERT dbo.utilisateurs ON;
-- NOTE: mot_de_passe is stored in plain text here (adminpass). Replace with hash later.
INSERT INTO dbo.utilisateurs (id, nom, mot_de_passe, role, created_at) VALUES
(1, N'Admin', 'adminpass', 'admin', '2025-08-12 15:49:34');
SET IDENTITY_INSERT dbo.utilisateurs OFF;

-- commandes
SET IDENTITY_INSERT dbo.commandes ON;
INSERT INTO dbo.commandes (id, table_id, utilisateur_id, date, total) VALUES
(10, 1, 1, '2025-08-12 15:49:58', 850.00),
(11, 4, 1, '2025-08-12 15:51:22', 150.00);
SET IDENTITY_INSERT dbo.commandes OFF;

-- commande_details
SET IDENTITY_INSERT dbo.commande_details ON;
INSERT INTO dbo.commande_details (id, commande_id, produit_id, quantite, prix) VALUES
(1, 10, 2, 1, 850.00),
(2, 11, 3, 1, 150.00);
SET IDENTITY_INSERT dbo.commande_details OFF;

COMMIT;
GO

-- Reseed identity columns so future inserts get next IDs (optional but recommended)
DBCC CHECKIDENT ('dbo.produits', RESEED);
DBCC CHECKIDENT ('dbo.tables_restaurant', RESEED);
DBCC CHECKIDENT ('dbo.utilisateurs', RESEED);
DBCC CHECKIDENT ('dbo.commandes', RESEED);
DBCC CHECKIDENT ('dbo.commande_details', RESEED);
DBCC CHECKIDENT ('dbo.paiements', RESEED);
DBCC CHECKIDENT ('dbo.caisse', RESEED);
GO

-- Done
PRINT 'Database Restaurant created/updated and sample data inserted.';
GO
