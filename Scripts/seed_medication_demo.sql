-- Demo data so you can try the Medication Plans & Reminders pages before the login module is merged.
-- Run it once in SQL Server Management Studio (or Visual Studio SQL Server Object Explorer) on RoshettaDB.
-- The controllers use UserId = 1 until the login is ready, so this script makes sure that user exists.
USE RoshettaDB;
GO
IF NOT EXISTS (SELECT 1 FROM APP_USER)
    INSERT INTO APP_USER (FullName, Email, Phone, PreferredLanguage, TimeZone, IsActive, CreatedAt)
    VALUES (N'Yahya Elwakeel', N'yahya@example.com', NULL, N'en', N'Egypt Standard Time', 1, SYSUTCDATETIME());

IF NOT EXISTS (SELECT 1 FROM MEDICINE WHERE NameEn = N'Panadol Advance 500mg')
    INSERT INTO MEDICINE (NameEn, NameAr) VALUES (N'Panadol Advance 500mg', N'بانادول ادفانس ٥٠٠ مجم');
IF NOT EXISTS (SELECT 1 FROM MEDICINE WHERE NameEn = N'Vitamin D')
    INSERT INTO MEDICINE (NameEn, NameAr) VALUES (N'Vitamin D', N'فيتامين د');
IF NOT EXISTS (SELECT 1 FROM MEDICINE WHERE NameEn = N'Omega 3')
    INSERT INTO MEDICINE (NameEn, NameAr) VALUES (N'Omega 3', N'أوميجا ٣');
IF NOT EXISTS (SELECT 1 FROM MEDICINE WHERE NameEn = N'Blood Pressure Pill')
    INSERT INTO MEDICINE (NameEn, NameAr) VALUES (N'Blood Pressure Pill', N'دواء الضغط');
GO
SELECT UserId, FullName FROM APP_USER;
SELECT MedicineId, NameEn FROM MEDICINE;
