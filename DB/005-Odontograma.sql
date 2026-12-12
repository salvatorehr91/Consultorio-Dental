-- DB/005-Odontograma.sql — Odontograma por paciente (2026-12-03)
-- Para bases que ya existen (correr una sola vez en SSMS).
-- Un registro por diente con algún estado distinto de Sano; el API
-- devuelve los 32 dientes (numeración FDI) con Sano por defecto.
USE ConsultorioDental;
GO

IF OBJECT_ID('dbo.Odontograma', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Odontograma (
        OdontogramaId      INT IDENTITY(1,1) PRIMARY KEY,
        PacienteId         INT NOT NULL
                               CONSTRAINT FK_Odontograma_Pacientes
                               FOREIGN KEY REFERENCES dbo.Pacientes(PacienteId),
        NumeroDiente       INT NOT NULL,
        Estado             NVARCHAR(20) NOT NULL DEFAULT 'Sano'
                               CHECK (Estado IN ('Sano','Caries','Obturado','Corona','Endodoncia','Ausente','Implante','Fracturado')),
        Notas              NVARCHAR(250) NULL,
        FechaActualizacion DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),

        CONSTRAINT UQ_Odontograma_Paciente_Diente UNIQUE (PacienteId, NumeroDiente)
    );

    CREATE INDEX IX_Odontograma_PacienteId ON dbo.Odontograma (PacienteId);
END
GO
