"""Fills the empty ground between the islands of a baked sheet with the nearest paint, so that small pictures of it do not bleed black. python fill.py in.png out.png [size]"""
import sys, numpy as np; from PIL import Image; from scipy import ndimage
im = Image.open(sys.argv[1]).convert('RGB'); a = np.array(im); empty = a.max(2) == 0
if 0 < empty.mean() < 1: at = ndimage.distance_transform_edt(empty, return_distances=False, return_indices=True); a = a[tuple(at)]
im = Image.fromarray(a); s = int(sys.argv[3]) if len(sys.argv) > 3 else im.width; (im if s == im.width else im.resize((s, s), Image.LANCZOS)).save(sys.argv[2])
