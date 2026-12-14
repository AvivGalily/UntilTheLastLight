"""Weighted CC0 upper arms, elbows, wrists and proper native equipment grips."""
import bpy,bmesh,sys,json,math
from pathlib import Path
from mathutils import Matrix,Vector
sys.path.insert(0,str(Path(__file__).parent))
import licensed_humans as H
import player_presence as P

def jacket(rig,side,frame):
    """Continuous canvas sleeve with turned cuff, piping and compressed folds."""
    def joint(name):return frame@rig.pose.bones[name+'.'+side].head
    wrist,elbow,shoulder=map(joint,('wrist','lowerarm01','upperarm01'))
    lower=(elbow-wrist).normalized();upper=(shoulder-elbow).normalized()
    length=(elbow-wrist).length
    across=lower.cross(upper).normalized()
    profile=[(.012,.022),(.011,.034),(.012,.039),(.015,.040),(.018,.039),
             (.019,.037),(.039,.039),(.041,.041),(.045,.041),(.047,.038),(.050,.042)]
    for i in range(63):
        s=.053+i*.0068
        profile.append((s,.044+.019*min(1,(s-.05)/.14)+.008*max(0,(s-length)/.22)))
    n=48;verts=[];faces=[];weights=[]
    for ix,(s,r) in enumerate(profile):
        centre=wrist+lower*min(length,s)+upper*max(0,s-length)
        t=max(0,min(1,(s-length+.06)/.12))
        along=lower.lerp(upper,t).normalized();sideways=along.cross(across)
        for i in range(n):
            a=i*math.tau/n
            fold=math.sin(s*135+2*math.sin(3*a+s*12))+math.sin(a*7+s*31)*.46
            radius=r+(.0038*fold if s>.05 else .00048*math.sin(24*a))
            verts.append(centre+radius*(across*math.cos(a)+sideways*math.sin(a)))
            blend=max(0,min(1,(s-.07)/.13))
            weights.append(((1-blend)*(1-t),blend*(1-t),t))
            if ix:
                j=(ix-1)*n+i;k=(ix-1)*n+(i+1)%n
                faces.append((j,k,k+n,j+n))
    mesh=bpy.data.meshes.new('Field jacket');mesh.from_pydata(verts,[],faces)
    mesh.materials.append(bpy.data.materials.new('PlayerSleeve'))
    uv=mesh.uv_layers.new()
    for p in mesh.polygons:
        p.use_smooth=True
        row,col=divmod(p.index,n)
        for l,dx,dy in zip(p.loop_indices,(0,1,1,0),(0,0,1,1)):
            uv.data[l].uv=((col+dx)/n,profile[row+dy][0]*2.3)
    ob=bpy.data.objects.new('Waxed canvas jacket',mesh);bpy.context.collection.objects.link(ob)
    for j,name in enumerate(('lowerarm02','lowerarm01','upperarm02')):
        group=ob.vertex_groups.new(name=name+'.'+side)
        for i,w in enumerate(weights):
            if w[j]>0:group.add([i],w[j],'REPLACE')
    return ob

receipts=[]
for trigger,side,radius in ((False,'R',.027),(True,'R',.030),(False,'L',.040)):
    rig,frame,name=P.grip(trigger,side,radius,True)
    allowed={'upperarm01.'+side}|{b.name for b in rig.pose.bones['upperarm01.'+side].children_recursive}
    meshes=[]
    for ob in list(bpy.context.scene.objects):
        if ob.type!='MESH':continue
        skin=any(m.name.startswith('HumanSkin') for m in ob.data.materials)
        if not skin:bpy.data.objects.remove(ob,do_unlink=True);continue
        accepted={v.index for v in ob.data.vertices if sum(g.weight for g in v.groups if ob.vertex_groups[g.group].name in allowed)>.5}
        bm=bmesh.new();bm.from_mesh(ob.data);bm.verts.ensure_lookup_table()
        bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.index not in accepted],context='VERTS');bm.to_mesh(ob.data);bm.free()
        if not len(ob.data.polygons):bpy.data.objects.remove(ob,do_unlink=True);continue
        for group in list(ob.vertex_groups):
            if group.name not in allowed:ob.vertex_groups.remove(group)
        for v in ob.data.vertices:
            total=sum(g.weight for g in v.groups)
            for g in list(v.groups):ob.vertex_groups[g.group].add([v.index],g.weight/total,'REPLACE')
        H.activate(ob);sub=ob.modifiers.new('Smooth anatomical skin','SUBSURF');sub.levels=2
        while ob.modifiers.find(sub.name)>0:bpy.ops.object.modifier_move_up(modifier=sub.name)
        bpy.ops.object.modifier_apply(modifier=sub.name)
        for m in ob.data.materials:m.name='PlayerSkin'
        for p in ob.data.polygons:p.use_smooth=True
        meshes.append(ob)
    for ob in meshes:
        for mod in list(ob.modifiers):
            if mod.type=='ARMATURE':
                mod.use_deform_preserve_volume=True
                H.activate(ob);bpy.ops.object.modifier_apply(modifier=mod.name)
        ob.data.transform(frame@ob.matrix_world);ob.parent=None;ob.matrix_world=Matrix.Identity(4)
    meshes.append(jacket(rig,side,frame))
    H.activate(rig);bpy.ops.object.mode_set(mode='POSE');bpy.ops.pose.armature_apply(selected=False);bpy.ops.object.mode_set(mode='OBJECT')
    rig.data.transform(frame);rig.matrix_world=Matrix.Identity(4);rig.name='EquipmentArm_'+side
    bpy.ops.object.select_all(action='DESELECT')
    for ob in meshes:ob.select_set(True)
    bpy.context.view_layer.objects.active=meshes[0];bpy.ops.object.join();ob=bpy.context.object;ob.name='Weighted anatomical '+name
    modifier=ob.modifiers.new('Shoulder elbow wrist and finger weights','ARMATURE');modifier.object=rig
    ob.parent=rig;ob.matrix_parent_inverse=Matrix.Identity(4)
    # FBX reads evaluated pose matrices, not just the changed rest-bone data.
    bpy.context.view_layer.update()
    vertex_count=len(ob.data.vertices)
    bpy.context.preferences.filepaths.save_version=0
    path=H.SOURCE/(name+'.blend');bpy.ops.wm.save_as_mainfile(filepath=str(path),compress=True)
    # Reload also refreshes Blender's FBX armature-rest cache after a data-space
    # rebase. Without it the mesh is canonical but exported bones stay in body space.
    bpy.ops.wm.open_mainfile(filepath=str(path),load_ui=False,use_scripts=False)
    bpy.ops.export_scene.fbx(filepath=str(H.MESH/(name+'.fbx')),object_types={'MESH','ARMATURE'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,use_mesh_modifiers=False,add_leaf_bones=False,use_armature_deform_only=True,bake_anim=False)
    receipts.append({'asset':name,'side':side,'gripRadius':radius,'gripStyle':'overhand cylinder, palm above and thumb at rear switch' if side=='L' else 'upper stock saddle with opposed thumb and separate trigger finger' if trigger else 'raised wrist, closed fingers and opposed thumb around axe handle','upper':'upperarm01.'+side,'lower':'lowerarm01.'+side,'wrist':'wrist.'+side,'geometry':'native CC0 skin and fitted clothing; normalized arm-only bone weights; proper rotation without reflection','source':'hanging_survivor_01.blend','reference':'ArtSource/References/EquipmentGrips/sources.json','runtime':'length-preserving shoulder/elbow/wrist IK with same-hand palm-directed elbow plane and distributed native forearm twist; no vertex shear'})
    print('WEIGHTED FIRST PERSON ARM',name,vertex_count,flush=True)
(H.ROOT/'ArtSource/FirstPersonArms.json').write_text(json.dumps({'arms':receipts},indent=2)+'\n')
