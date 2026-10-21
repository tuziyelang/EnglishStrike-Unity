"""Remove all non-terrain preview objects to make a single-mesh portable GLB.
Apply against Snake Hill DEM Blender V2 (project revision 2) after the 65x73 grid rebuild.
The original V2 visualization remains accessible in historical Blender revision 2.
"""
import bpy
scene=bpy.context.scene
terrain=bpy.data.objects['SRTM_SnakeHill_Grounded_518x597m']
assert terrain.type=='MESH' and len(terrain.data.vertices)==4745
assert len(terrain.data.polygons)==4608
for obj in list(bpy.data.objects):
    if obj is not terrain and obj.type not in {'CAMERA','LIGHT'}:
        bpy.data.objects.remove(obj,do_unlink=True)
terrain.name='WUHAN_SNAKEHILL_TERRAIN_ONLY_518x597m'
terrain['asset_role']='TERRAIN_ONLY_REAL_DEM_NO_ARTIST_ROAD_OR_TOWER'
terrain['source']='Mapzen Terrain Tiles N30E114 / SRTM; 65x73 bilinear sampled grid'
terrain['source_license']='SRTM public input data courtesy USGS, Mapzen attribution'
terrain['grid_source_resolution_m_approx']=30
terrain['resampled_grid']='65 columns x 73 rows, NOT 8m survey'
terrain['world_origin_lonlat']='114.2976 E, 30.5470 N'
terrain['axis']='Blender X-east Y-south Z-up; relative to 40m EGM96-ish datum'
terrain['unapproved_for_game']=True
scene['status']='Terrain-only DEM, no props or landmark geometry'
result={'mesh_count':sum(o.type=='MESH' for o in bpy.data.objects),
        'vertices':len(terrain.data.vertices),
        'triangles':2*len(terrain.data.polygons)}
