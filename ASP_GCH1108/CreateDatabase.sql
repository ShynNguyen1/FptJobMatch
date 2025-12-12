-- Script to create database for ASP_GCH1108 project
-- Run this script in SQL Server Management Studio or using sqlcmd

-- Create database if it doesn't exist
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'ASP_GCH1108_DB')
BEGIN
    CREATE DATABASE ASP_GCH1108_DB;
    PRINT 'Database ASP_GCH1108_DB created successfully.';
END
ELSE
BEGIN
    PRINT 'Database ASP_GCH1108_DB already exists.';
END
GO

-- Use the database
USE ASP_GCH1108_DB;
GO

PRINT 'Database setup completed. You can now run the application.';
GO

