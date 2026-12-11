This folder needs one file: aircraftDatabase.csv

Download it from:
  https://s3.opensky-network.org/data-samples/metadata/aircraftDatabase.csv

or via the download page (may require registration for the full/latest dataset):
  https://opensky-network.org/data/aircraft

Save it as:
  Assets/AircraftDb/aircraftDatabase.csv

It's ~100+ MB uncompressed for the full dataset - fine to ship as a build
asset, but consider .gitignore-ing it and documenting the download step
for contributors instead of committing it to source control.

AircraftTypeLookup.LoadFromCsv() reads only the "icao24" and "typecode"
columns and is tolerant of a missing file (it just disables type lookups
and everyone gets the "Unidentified" icon) - so the app still runs fine
without this file, just without per-type icons.
