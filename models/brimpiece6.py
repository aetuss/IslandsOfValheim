# The Hafdis's Fragment (the shared shape and its marks: _fragment.py)
#   blender --background --factory-startup --python models/brimpiece6.py -- <out folder>
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _fragment import make
make(6)
