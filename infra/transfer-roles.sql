-- infra/setup.ps1 runs this as the Entra administrator after the migration. Operators of the og tool
-- join one of these roles. Neither reaches households, admin documents or policy changes.
IF DATABASE_PRINCIPAL_ID('oggio_transfer_reader') IS NULL
  CREATE ROLE oggio_transfer_reader
IF DATABASE_PRINCIPAL_ID('oggio_transfer_writer') IS NULL
  CREATE ROLE oggio_transfer_writer
ALTER ROLE oggio_transfer_reader ADD MEMBER oggio_transfer_writer
GO
IF OBJECT_ID('dbo.TransferFeeds') IS NOT NULL
  GRANT SELECT ON dbo.TransferFeeds TO oggio_transfer_reader
IF OBJECT_ID('dbo.TransferSourceDirectory') IS NOT NULL
  GRANT SELECT ON dbo.TransferSourceDirectory TO oggio_transfer_reader
IF OBJECT_ID('dbo.TransferEventDetails') IS NOT NULL
  GRANT SELECT ON dbo.TransferEventDetails TO oggio_transfer_reader
IF OBJECT_ID('dbo.AddEventDetail') IS NOT NULL
  GRANT EXECUTE ON dbo.AddEventDetail TO oggio_transfer_writer
-- Writers change production through procedures only.
IF OBJECT_ID('dbo.ApplyEventImport') IS NOT NULL
  GRANT EXECUTE ON dbo.ApplyEventImport TO oggio_transfer_writer
-- An export reads one consistent view of the feeds. Azure SQL enables this by default.
IF EXISTS (SELECT 1 FROM sys.databases WHERE database_id = DB_ID() AND snapshot_isolation_state = 0)
  ALTER DATABASE CURRENT SET ALLOW_SNAPSHOT_ISOLATION ON
GO
