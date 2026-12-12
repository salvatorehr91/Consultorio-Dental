-- DB/004-Dentista.sql — Rol Dentista (2026-12-03)
-- Para bases que ya existen (correr una sola vez en SSMS).
-- 1. El rol Dentista entra al CHECK de dbo.Usuarios.
-- 2. El usuario Dentista va ligado a un dentista (DentistaId).
-- Un dentista tiene a lo más un usuario (así "sus citas" son
-- siempre las del dentista ligado a su sesión).
USE ConsultorioDental;
GO

-- El CHECK original no tenía nombre (SQL Server le puso uno
-- automático), así que se busca por la tabla y se quita.
DECLARE @check NVARCHAR(128);
SELECT @check = c.name
FROM sys.check_constraints c
WHERE c.parent_object_id = OBJECT_ID('dbo.Usuarios')
  AND c.definition LIKE '%Recepcionista%';

IF @check IS NOT NULL
    EXEC('ALTER TABLE dbo.Usuarios DROP CONSTRAINT [' + @check + ']');
GO

ALTER TABLE dbo.Usuarios
    ADD CONSTRAINT CK_Usuarios_Rol CHECK (Rol IN ('Admin', 'Recepcionista', 'Dentista'));
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('dbo.Usuarios') AND name = 'DentistaId')
BEGIN
    ALTER TABLE dbo.Usuarios
        ADD DentistaId INT NULL
            CONSTRAINT FK_Usuarios_Dentistas FOREIGN KEY REFERENCES dbo.Dentistas(DentistaId);
    CREATE INDEX IX_Usuarios_DentistaId ON dbo.Usuarios (DentistaId);
END
GO

-- Un dentista activo con un solo usuario activo ligado.
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.Usuarios') AND name = 'UQ_Usuarios_DentistaId_Activo')
BEGIN
    CREATE UNIQUE INDEX UQ_Usuarios_DentistaId_Activo
        ON dbo.Usuarios (DentistaId)
        WHERE DentistaId IS NOT NULL AND Activo = 1;
END
GO
