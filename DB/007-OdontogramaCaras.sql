-- DB/007-OdontogramaCaras.sql — Caras del diente (2026-12-03)
-- Para bases que ya existen (correr una sola vez en SSMS).
-- Cada diente del odontograma se divide en 5 caras (Oclusal,
-- Mesial, Distal, Vestibular, Lingual), cada una con su propio
-- estado. Solo se guarda la fila de la cara cuando deja de estar
-- Sana; la cara sin fila es Sana. El Estado del diente (tabla
-- Odontograma) se mantiene como resumen: la primera cara no Sana
-- en el orden Oclusal, Mesial, Distal, Vestibular, Lingual.
USE ConsultorioDental;
GO

IF OBJECT_ID('dbo.OdontogramaCara', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OdontogramaCara (
        OdontogramaId INT NOT NULL
                         CONSTRAINT FK_OdontogramaCara_Odontograma
                         FOREIGN KEY REFERENCES dbo.Odontograma(OdontogramaId),
        Cara          NVARCHAR(20) NOT NULL,
        Estado        NVARCHAR(20) NOT NULL
                         CONSTRAINT CK_OdontogramaCara_Estado CHECK
                         (Estado IN ('Sano','Caries','Obturado','Corona','Endodoncia','Ausente','Implante','Fracturado')),

        CONSTRAINT PK_OdontogramaCara PRIMARY KEY (OdontogramaId, Cara)
    );

    CREATE INDEX IX_OdontogramaCara_OdontogramaId ON dbo.OdontogramaCara (OdontogramaId);
END
GO
