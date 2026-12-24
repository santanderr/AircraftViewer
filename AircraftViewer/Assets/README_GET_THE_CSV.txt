You don't need to get aircraftDatabase.csv yourself: the app downloads it on first start
and keeps it in your user data folder (on Windows: %LOCALAPPDATA%\AircraftViewer).

To build the app with its own copy instead, download the file from
  https://s3.opensky-network.org/data-samples/metadata/aircraft-database-complete-2025-08.csv

and save it as
  Assets/AircraftDb/aircraftDatabase.csv

The full file is about 110 MB. If yours is much smaller, its download was cut off; the app
notices that and downloads the file itself. The file is in .gitignore because of its size.
