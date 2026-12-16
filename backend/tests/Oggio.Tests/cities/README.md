# Fictional city maps

These two tiny MMDB files exercise the same in-process reader as the deployed
maps. They contain only invented assignments for documentation and private
networks. To regenerate with Python and `mmdb-writer==0.2.7`, run this in
the fixture directory.

```python
from mmdb_writer import MMDBWriter
from netaddr import IPSet

for version, network, city, private in [
    (4, "192.0.2.0/24", "Ottawa", "10.0.0.0/8"),
    (6, "2001:db8:1::/48", "Montréal", "fd00::/8"),
]:
    db = MMDBWriter(ip_version=version, database_type="Synthetic",
                    description="Fictional sign-in fixtures")
    db.insert_network(IPSet([network]), {
        "city": city, "postcode": "unused-postcode", "latitude": 42.0, "country_code": "CA",
    })
    db.insert_network(IPSet([private]), {"city": "Should never be stored"})
    db.to_db_file(f"dbip-city-ipv{version}.mmdb")
```
