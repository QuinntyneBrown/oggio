-- Run as Entra administrator in oggio after migrations, with sqlcmd variables.
DECLARE @api uniqueidentifier = '$(ApiClientId)'
DECLARE @job uniqueidentifier = '$(JobClientId)'
DECLARE @apiSid varchar(34) = CONVERT(varchar(34),CONVERT(varbinary(16),@api),1)
DECLARE @jobSid varchar(34) = CONVERT(varchar(34),CONVERT(varbinary(16),@job),1)

IF USER_ID('oggio-api') IS NULL
  EXEC ('CREATE USER [oggio-api] WITH SID = ' + @apiSid + ', TYPE = E')
IF USER_ID('oggio-job') IS NULL
  EXEC ('CREATE USER [oggio-job] WITH SID = ' + @jobSid + ', TYPE = E')

GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.Families TO [oggio-api]
GRANT SELECT ON dbo.Feeds TO [oggio-api]
GRANT SELECT, INSERT, UPDATE ON dbo.Feeds TO [oggio-job]
GO
