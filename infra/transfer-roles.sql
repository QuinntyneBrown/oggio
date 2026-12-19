-- infra/setup.ps1 runs this as the Entra administrator after the migration. Operators of the og tool
-- join one of these roles. None reaches households or policy changes. Only the image writer reaches the
-- Admin catalogue to change it, and only through one view and two procedures (L2-351). Only the collection writer
-- reaches collections, and only through views and procedures that change drafts alone (L2-357, L2-362). Only the
-- collection publisher can make a draft what families see, through one more procedure (L2-362).
IF DATABASE_PRINCIPAL_ID('oggio_transfer_reader') IS NULL
  CREATE ROLE oggio_transfer_reader
IF DATABASE_PRINCIPAL_ID('oggio_transfer_writer') IS NULL
  CREATE ROLE oggio_transfer_writer
IF DATABASE_PRINCIPAL_ID('oggio_image_writer') IS NULL
  CREATE ROLE oggio_image_writer
IF DATABASE_PRINCIPAL_ID('oggio_collection_writer') IS NULL
  CREATE ROLE oggio_collection_writer
IF DATABASE_PRINCIPAL_ID('oggio_collection_publisher') IS NULL
  CREATE ROLE oggio_collection_publisher
IF DATABASE_PRINCIPAL_ID('oggio_restaurant_reader') IS NULL
  CREATE ROLE oggio_restaurant_reader
IF DATABASE_PRINCIPAL_ID('oggio_restaurant_writer') IS NULL
  CREATE ROLE oggio_restaurant_writer
IF DATABASE_PRINCIPAL_ID('oggio_tag_reader') IS NULL
  CREATE ROLE oggio_tag_reader
IF DATABASE_PRINCIPAL_ID('oggio_tag_writer') IS NULL
  CREATE ROLE oggio_tag_writer
ALTER ROLE oggio_transfer_reader ADD MEMBER oggio_transfer_writer
-- Finding events reads the same feeds as an export.
ALTER ROLE oggio_transfer_reader ADD MEMBER oggio_image_writer
-- og checks every production target by reading the feeds' shape, as for an export.
ALTER ROLE oggio_transfer_reader ADD MEMBER oggio_collection_writer
-- A publisher can do everything a collection writer can.
ALTER ROLE oggio_collection_writer ADD MEMBER oggio_collection_publisher
-- og restaurants list and show read the restaurant tables and nothing else (L2-378). The role joins the
-- transfer reader because og checks every production target by reading the feeds' shape.
ALTER ROLE oggio_transfer_reader ADD MEMBER oggio_restaurant_reader
-- A writer changes one restaurant through two procedures (L2-379) and can read what a reader can.
ALTER ROLE oggio_restaurant_reader ADD MEMBER oggio_restaurant_writer
-- A collection writer reads restaurants, to add them to a collection by link (L2-383).
ALTER ROLE oggio_restaurant_reader ADD MEMBER oggio_collection_writer
GO
IF OBJECT_ID('dbo.Restaurants') IS NOT NULL
  GRANT SELECT ON dbo.Restaurants TO oggio_restaurant_reader
IF OBJECT_ID('dbo.RestaurantSlugs') IS NOT NULL
  GRANT SELECT ON dbo.RestaurantSlugs TO oggio_restaurant_reader
IF OBJECT_ID('dbo.RestaurantPhotos') IS NOT NULL
  GRANT SELECT (Id, RestaurantId, Position, IsCover, Alt, Origin, Model, Prompt) ON dbo.RestaurantPhotos TO oggio_restaurant_reader
IF OBJECT_ID('dbo.SetRestaurantStatus') IS NOT NULL
  GRANT EXECUTE ON dbo.SetRestaurantStatus TO oggio_restaurant_writer
IF OBJECT_ID('dbo.CreateRestaurant') IS NOT NULL
  GRANT EXECUTE ON dbo.CreateRestaurant TO oggio_restaurant_writer
IF OBJECT_ID('dbo.UpdateRestaurant') IS NOT NULL
  GRANT EXECUTE ON dbo.UpdateRestaurant TO oggio_restaurant_writer
IF OBJECT_ID('dbo.AddRestaurantPhoto') IS NOT NULL
  GRANT EXECUTE ON dbo.AddRestaurantPhoto TO oggio_restaurant_writer
IF OBJECT_ID('dbo.AddGeneratedRestaurantPhoto') IS NOT NULL
  GRANT EXECUTE ON dbo.AddGeneratedRestaurantPhoto TO oggio_restaurant_writer
IF OBJECT_ID('dbo.RemoveRestaurantPhoto') IS NOT NULL
  GRANT EXECUTE ON dbo.RemoveRestaurantPhoto TO oggio_restaurant_writer
IF OBJECT_ID('dbo.RemoveRestaurant') IS NOT NULL
  GRANT EXECUTE ON dbo.RemoveRestaurant TO oggio_restaurant_writer
-- og tags list reads staff's tags (L2-397). To name an item it also reads the feeds, the restaurants and the films
-- of the film feed, through one view that shows that document alone.
ALTER ROLE oggio_transfer_reader ADD MEMBER oggio_tag_reader
ALTER ROLE oggio_restaurant_reader ADD MEMBER oggio_tag_reader
-- A writer changes the tags of one item through one procedure and can read what a reader can.
ALTER ROLE oggio_tag_reader ADD MEMBER oggio_tag_writer
IF OBJECT_ID('dbo.ItemTags') IS NOT NULL
  GRANT SELECT ON dbo.ItemTags TO oggio_tag_reader
IF OBJECT_ID('dbo.TaggableFilms') IS NOT NULL
  GRANT SELECT ON dbo.TaggableFilms TO oggio_tag_reader
IF OBJECT_ID('dbo.SetItemTags') IS NOT NULL
  GRANT EXECUTE ON dbo.SetItemTags TO oggio_tag_writer
-- It renames or deletes a tag on every item through one procedure each (L2-401).
IF OBJECT_ID('dbo.RenameItemTag') IS NOT NULL
  GRANT EXECUTE ON dbo.RenameItemTag TO oggio_tag_writer
IF OBJECT_ID('dbo.DeleteItemTag') IS NOT NULL
  GRANT EXECUTE ON dbo.DeleteItemTag TO oggio_tag_writer
-- An event file carries the tags of its events (L2-397): an export reads them and an import adds them.
IF OBJECT_ID('dbo.ItemTags') IS NOT NULL
  GRANT SELECT ON dbo.ItemTags TO oggio_transfer_reader
IF OBJECT_ID('dbo.SetItemTags') IS NOT NULL
  GRANT EXECUTE ON dbo.SetItemTags TO oggio_transfer_writer
-- Counting a collection whose rule uses `tag` reads the tags of events (L2-396).
IF OBJECT_ID('dbo.ItemTags') IS NOT NULL
  GRANT SELECT ON dbo.ItemTags TO oggio_collection_writer
-- An export of restaurants carries their tags, and an update of them stores tags through the same procedure.
IF OBJECT_ID('dbo.ItemTags') IS NOT NULL
  GRANT SELECT ON dbo.ItemTags TO oggio_restaurant_reader
IF OBJECT_ID('dbo.SetItemTags') IS NOT NULL
  GRANT EXECUTE ON dbo.SetItemTags TO oggio_restaurant_writer
GO
IF OBJECT_ID('dbo.TransferFeeds') IS NOT NULL
  GRANT SELECT ON dbo.TransferFeeds TO oggio_transfer_reader
IF OBJECT_ID('dbo.TransferSourceDirectory') IS NOT NULL
  GRANT SELECT ON dbo.TransferSourceDirectory TO oggio_transfer_reader
-- Writers change production through this procedure alone.
IF OBJECT_ID('dbo.ApplyEventImport') IS NOT NULL
  GRANT EXECUTE ON dbo.ApplyEventImport TO oggio_transfer_writer
IF OBJECT_ID('dbo.ImageCatalogue') IS NOT NULL
  GRANT SELECT ON dbo.ImageCatalogue TO oggio_image_writer
IF OBJECT_ID('dbo.AddEventImage') IS NOT NULL
  GRANT EXECUTE ON dbo.AddEventImage TO oggio_image_writer
IF OBJECT_ID('dbo.SaveEventImages') IS NOT NULL
  GRANT EXECUTE ON dbo.SaveEventImages TO oggio_image_writer
IF OBJECT_ID('dbo.CollectionBook') IS NOT NULL
  GRANT SELECT ON dbo.CollectionBook TO oggio_collection_writer
IF OBJECT_ID('dbo.AddCollectionHero') IS NOT NULL
  GRANT EXECUTE ON dbo.AddCollectionHero TO oggio_collection_writer
IF OBJECT_ID('dbo.SaveCollectionHero') IS NOT NULL
  GRANT EXECUTE ON dbo.SaveCollectionHero TO oggio_collection_writer
-- Counting a collection's events reads which have a described picture and the score families see.
IF OBJECT_ID('dbo.ImageCatalogue') IS NOT NULL
  GRANT SELECT ON dbo.ImageCatalogue TO oggio_collection_writer
IF OBJECT_ID('dbo.CollectionScores') IS NOT NULL
  GRANT SELECT ON dbo.CollectionScores TO oggio_collection_writer
IF OBJECT_ID('dbo.SaveCollectionEdits') IS NOT NULL
  GRANT EXECUTE ON dbo.SaveCollectionEdits TO oggio_collection_writer
IF OBJECT_ID('dbo.PublishCollections') IS NOT NULL
  GRANT EXECUTE ON dbo.PublishCollections TO oggio_collection_publisher
-- An export reads one consistent view of the feeds. Azure SQL enables this by default.
IF EXISTS (SELECT 1 FROM sys.databases WHERE database_id = DB_ID() AND snapshot_isolation_state = 0)
  ALTER DATABASE CURRENT SET ALLOW_SNAPSHOT_ISOLATION ON
GO
