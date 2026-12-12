# Torn Map: The Dvergr Outpost (the shared sheet and its drawing: _storymap.py)
#   blender --background --factory-startup --python models/storymap5.py -- <out folder>
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _storymap import make
make("5")
