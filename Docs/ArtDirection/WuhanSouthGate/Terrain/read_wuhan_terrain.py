"""Wuhan Snake Hill public DEM excerpt reader; standard library only.
65 x 73 sample grid is bilinear-interpolated from ~30 metre DEM (NOT 8m surveyed).
"""
import csv
from pathlib import Path
from math import floor

LON_MIN, LON_MAX = 114.2949, 114.3003
LAT_MIN, LAT_MAX = 30.5443, 30.5497
COLS, ROWS = 65, 73

def load_grid(path):
    with open(path, encoding="utf-8", newline="") as file:
        rows = [[int(x) for x in row] for row in
                csv.reader(line for line in file if not line.startswith("#"))]
    assert len(rows) == ROWS and all(len(row) == COLS for row in rows)
    assert all(0 <= v <= 65535 for row in rows for v in row)
    return rows

def elevation_m(grid, lon, lat):
    """Approximate EGM96 absolute elevation (metres); bilinear interpolation."""
    if not (LON_MIN <= lon <= LON_MAX and LAT_MIN <= lat <= LAT_MAX):
        raise ValueError("Point outside Wuhan DEM excerpt bounds")
    u = (lon-LON_MIN)/(LON_MAX-LON_MIN)*(COLS-1)
    v = (LAT_MAX-lat)/(LAT_MAX-LAT_MIN)*(ROWS-1)
    i = min(COLS-2, int(floor(u)))
    j = min(ROWS-2, int(floor(v)))
    dx = u-i
    dy = v-j
    cm = (grid[j][i]*(1-dx)*(1-dy) + grid[j][i+1]*dx*(1-dy)
          + grid[j+1][i]*(1-dx)*dy + grid[j+1][i+1]*dx*dy)
    return cm / 100.0

def unity_local_y(grid, lon, lat, reference_height_m):
    return elevation_m(grid, lon, lat) - reference_height_m

if __name__ == "__main__":
    g = load_grid(Path(__file__).parent / "Wuhan_SnakeHill_65x73_HeightCM.csv")
    for name,lon,lat in [
        ("YellowCraneTower",114.297043,30.547084),
        ("SouthGate",114.299098,30.545719),
        ("EastRoadEast",114.2998925,30.5454695),
        ("EastRoadWest",114.2989991,30.5455614)]:
        print(name, round(elevation_m(g,lon,lat), 2), "m (approx)")
