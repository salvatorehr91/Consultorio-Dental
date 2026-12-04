-- DB/006-FichaClinica.sql — Ficha clínica y dientes de la cita (2026-12-03)
-- Para bases que ya existen (correr una sola vez en SSMS).
-- 1. La ficha clínica del paciente: historia médica (alertas,
--    enfermedades, medicamentos) en dbo.Pacientes.
-- 2. Los dientes que recibirán tratamiento en cada cita:
--    dbo.CitaDientes (CitaId, NumeroDiente), en numeración FDI.
USE ConsultorioDental;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('dbo.Pacientes') AND name = 'AlertasMedicas')
    ALTER TABLE dbo.Pacientes ADD AlertasMedicas NVARCHAR(500) NULL;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('dbo.Pacientes') AND name = 'Enfermedades')
    ALTER TABLE dbo.Pacientes ADD Enfermedades NVARCHAR(500) NULL;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('dbo.Pacientes') AND name = 'Medicamentos')
    ALTER TABLE dbo.Pacientes ADD Medicamentos NVARCHAR(500) NULL;
GO

IF OBJECT_ID('dbo.CitaDientes', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CitaDientes (
        CitaId       INT NOT NULL
                         CONSTRAINT FK_CitaDientes_Citas
                         FOREIGN KEY REFERENCES dbo.Citas(CitaId),
        NumeroDiente INT NOT NULL,

        CONSTRAINT PK_CitaDientes PRIMARY KEY (CitaId, NumeroDiente)
    );

    CREATE INDEX IX_CitaDientes_NumeroDiente ON dbo.CitaDientes (NumeroDiente);
END
GO
