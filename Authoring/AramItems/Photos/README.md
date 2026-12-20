# ARAM item photos

The 36 photos are Cleveland Museum of Art open-access collection images, CC0. See [museum API and rights](https://www.clevelandart.org/open-access-api) and [object pages, image URLs and item IDs](Sources.json). The photos represent fictional equipment. For example, the Mill Axe uses a ritual axe and the Rootstock Helm uses a historic helmet.

Run Collect.ps1 with PowerShell 7 to cache the listed photos under Library/AramPhotos. Then run Atlas.py with Python and Pillow. The source sheet in Library/AramPhotos/ref.png uses a 150-unit grid per item. Hand-traced paths remove each background. Rotation and proportion adjustments keep narrow weapons legible. Downsampling, palette reduction and nearest-neighbour scaling give each cutout a coarse texture. The script writes the transparent 6 by 6 atlas to Assets/ChudSelect/Frontend/Resources/Aram/ItemPhotos.png and a dark-background proof to Library/AramPhotos/proof.png.
