from pathlib import Path
folder=Path(__file__).resolve().parent
exec((folder/'bake.py').read_text().split('# Plan elbow swivel')[0])
poles={};twists={}
exec((folder/'quick.py').read_text())
