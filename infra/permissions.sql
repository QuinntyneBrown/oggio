-- infra/setup.ps1 runs this as the Entra administrator, before and after the first migration.
DECLARE @api uniqueidentifier = '$(ApiClientId)'
DECLARE @job uniqueidentifier = '$(JobClientId)'
DECLARE @migrate uniqueidentifier = '$(MigrateClientId)'
DECLARE @apiSid varchar(34) = CONVERT(varchar(34),CONVERT(varbinary(16),@api),1)
DECLARE @jobSid varchar(34) = CONVERT(varchar(34),CONVERT(varbinary(16),@job),1)
DECLARE @migrateSid varchar(34) = CONVERT(varchar(34),CONVERT(varbinary(16),@migrate),1)

IF USER_ID('oggio-api') IS NULL
  EXEC ('CREATE USER [oggio-api] WITH SID = ' + @apiSid + ', TYPE = E')
IF USER_ID('oggio-job') IS NULL
  EXEC ('CREATE USER [oggio-job] WITH SID = ' + @jobSid + ', TYPE = E')
IF USER_ID('oggio-migrate') IS NULL
  EXEC ('CREATE USER [oggio-migrate] WITH SID = ' + @migrateSid + ', TYPE = E')
ALTER ROLE db_ddladmin ADD MEMBER [oggio-migrate]
ALTER ROLE db_datareader ADD MEMBER [oggio-migrate]
ALTER ROLE db_datawriter ADD MEMBER [oggio-migrate]

IF OBJECT_ID('dbo.Families') IS NOT NULL
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.Families TO [oggio-api]
IF OBJECT_ID('dbo.Feeds') IS NOT NULL
BEGIN
  GRANT SELECT ON dbo.Feeds TO [oggio-api]
  GRANT SELECT, INSERT, UPDATE ON dbo.Feeds TO [oggio-job]
END
IF OBJECT_ID('dbo.TransferSources') IS NOT NULL
BEGIN
  -- Managed source changes keep the directory in step. The release fills the rest.
  GRANT SELECT, INSERT, UPDATE ON dbo.TransferSources TO [oggio-api]
  GRANT SELECT ON dbo.TransferSources TO [oggio-job]
END
IF OBJECT_ID('dbo.EventScores') IS NOT NULL
BEGIN
  GRANT SELECT ON dbo.EventScores TO [oggio-api]
  GRANT SELECT, INSERT, UPDATE ON dbo.EventScores TO [oggio-job]
END
IF OBJECT_ID('dbo.KeptEvents') IS NOT NULL
BEGIN
  -- Only a refresh keeps or erases a finished event. Event pages read them (L2-298).
  GRANT SELECT ON dbo.KeptEvents TO [oggio-api]
  GRANT SELECT, INSERT, DELETE ON dbo.KeptEvents TO [oggio-job]
END
IF OBJECT_ID('dbo.EventDetails') IS NOT NULL
BEGIN
  -- Staff add optional details in Oggio Admin. Event pages read them (L2-304).
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.EventDetails TO [oggio-api]
  GRANT SELECT, DELETE ON dbo.EventDetails TO [oggio-job]
END
IF OBJECT_ID('dbo.ItemTags') IS NOT NULL
BEGIN
  -- Staff tag events, restaurants and films in Oggio Admin. The daily refresh erases the tags of expired events (L2-391).
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.ItemTags TO [oggio-api]
  GRANT SELECT, DELETE ON dbo.ItemTags TO [oggio-job]
END
IF OBJECT_ID('dbo.TagStyles') IS NOT NULL
BEGIN
  -- Staff give a tag a colour and a meaning in Oggio Admin (L2-400).
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.TagStyles TO [oggio-api]
END
IF OBJECT_ID('dbo.EventEmbeddings') IS NOT NULL
BEGIN
  -- Discovery keeps every event's vector current and deletes those of events that left. The API reads them, and
  -- embeds an event that has none yet (L2-318).
  GRANT SELECT, INSERT, UPDATE ON dbo.EventEmbeddings TO [oggio-api]
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.EventEmbeddings TO [oggio-job]
END
IF OBJECT_ID('dbo.AdminDocuments') IS NOT NULL
BEGIN
  GRANT SELECT, INSERT, UPDATE ON dbo.AdminDocuments TO [oggio-api]
  -- The nightly step reads the carousels and stores suggestions and the month's model calls.
  GRANT SELECT, INSERT, UPDATE ON dbo.AdminDocuments TO [oggio-job]
END
IF OBJECT_ID('dbo.AdminPhotos') IS NOT NULL
  GRANT SELECT, INSERT, DELETE ON dbo.AdminPhotos TO [oggio-api]
IF OBJECT_ID('dbo.DataProtectionKeys') IS NOT NULL
  GRANT SELECT, INSERT ON dbo.DataProtectionKeys TO [oggio-api]
IF OBJECT_ID('dbo.DeletionKeys') IS NOT NULL
  GRANT SELECT, INSERT, DELETE ON dbo.DeletionKeys TO [oggio-api]
IF OBJECT_ID('dbo.Exports') IS NOT NULL
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.Exports TO [oggio-api]
IF OBJECT_ID('dbo.Accounts') IS NOT NULL
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.Accounts TO [oggio-api]
IF OBJECT_ID('dbo.AccountSessions') IS NOT NULL
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.AccountSessions TO [oggio-api]
IF OBJECT_ID('dbo.PushSubscriptions') IS NOT NULL
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.PushSubscriptions TO [oggio-api]
IF OBJECT_ID('dbo.EmailSends') IS NOT NULL
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.EmailSends TO [oggio-api]
-- The migration supplies all 100 slots. The API only reserves them.
IF OBJECT_ID('dbo.MailSlots') IS NOT NULL
  GRANT SELECT, UPDATE ON dbo.MailSlots TO [oggio-api]
IF OBJECT_ID('dbo.PushSends') IS NOT NULL
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.PushSends TO [oggio-api]
IF OBJECT_ID('dbo.AuthAttempts') IS NOT NULL
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.AuthAttempts TO [oggio-api]
IF OBJECT_ID('dbo.PendingIdentities') IS NOT NULL
  GRANT SELECT, INSERT, DELETE ON dbo.PendingIdentities TO [oggio-api]
IF OBJECT_ID('dbo.HouseholdKeys') IS NOT NULL
  GRANT SELECT, INSERT, DELETE ON dbo.HouseholdKeys TO [oggio-api]
IF OBJECT_ID('dbo.ImportRuns') IS NOT NULL
  GRANT SELECT, INSERT, UPDATE ON dbo.ImportRuns TO [oggio-api]
IF OBJECT_ID('dbo.ImportParts') IS NOT NULL
  GRANT SELECT, INSERT, DELETE ON dbo.ImportParts TO [oggio-api]
IF OBJECT_ID('dbo.ShareContacts') IS NOT NULL
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.ShareContacts TO [oggio-api]
IF OBJECT_ID('dbo.Shares') IS NOT NULL
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.Shares TO [oggio-api]
IF OBJECT_ID('dbo.ShareStops') IS NOT NULL
  GRANT SELECT, INSERT, DELETE ON dbo.ShareStops TO [oggio-api]
IF OBJECT_ID('dbo.CollectionSubscriptions') IS NOT NULL
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.CollectionSubscriptions TO [oggio-api]
IF OBJECT_ID('dbo.CollectionSends') IS NOT NULL
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.CollectionSends TO [oggio-api]
IF OBJECT_ID('dbo.CollectionMembers') IS NOT NULL
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.CollectionMembers TO [oggio-api]
IF OBJECT_ID('dbo.CollectionMailings') IS NOT NULL
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.CollectionMailings TO [oggio-api]
IF OBJECT_ID('dbo.Restaurants') IS NOT NULL
BEGIN
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.Restaurants TO [oggio-api]
  -- The daily refresh reads which restaurants exist, to erase the tags of those that are gone (L2-391).
  GRANT SELECT ON dbo.Restaurants TO [oggio-job]
END
IF OBJECT_ID('dbo.RestaurantSlugs') IS NOT NULL
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.RestaurantSlugs TO [oggio-api]
IF OBJECT_ID('dbo.RestaurantPhotos') IS NOT NULL
  GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.RestaurantPhotos TO [oggio-api]
GO
-- Limit the worker's cleanup authority to expired discovery history.
CREATE OR ALTER PROCEDURE dbo.CleanDiscoveryHistory AS
BEGIN
  SET NOCOUNT ON
  DELETE d FROM dbo.AdminDocuments d
    INNER JOIN dbo.AdminDocuments r ON r.Id LIKE 'run-%'
      AND (d.Id = r.Id OR d.Id = 'events-' + SUBSTRING(r.Id, 5, 32))
    WHERE TRY_CONVERT(datetimeoffset, JSON_VALUE(CASE WHEN ISJSON(r.Data) = 1 THEN r.Data END, '$.QueuedAt'))
      < DATEADD(day, -90, SYSUTCDATETIME())
END
GO
GRANT EXECUTE ON dbo.CleanDiscoveryHistory TO [oggio-job]
GO
