# ARAM shop photo sources

The shop icons are no longer photos. They are painted by `Authoring/AramItems/Icons.py` (see the parent README).

These Cleveland Museum of Art open-access records (CC0) stay because the shop shader still samples five of them as surface photos (Glass, Jar, Binding, Pages and Brocade in `Resources/Aram/Wares`). See [museum API and rights](https://www.clevelandart.org/open-access-api) and [object pages and image URLs](Sources.json). `Collect.ps1` caches the listed photos under Library/AramPhotos with PowerShell 7.
