"""Bangun ulang sg_templates.json dari graph contoh bawaan package Shader Graph/URP.

usage: python build_templates.py <path ke Library/PackageCache sebuah project Unity 6000.6>
Hanya diperlukan bila versi Shader Graph berubah; sg_templates.json yang ada sudah sesuai 17.6.
"""
import json, glob, copy, os, sys
from sgparse import load
P = os.path.join(sys.argv[1] if len(sys.argv) > 1 else '../../FP_UnityProject/Library/PackageCache', '')
files = sorted(glob.glob(P+'**/*.shadergraph', recursive=True))
# prefer the cross-pipeline templates first (newest serialization)
files.sort(key=lambda f: (0 if 'GraphTemplates' in f else 1 if 'NodeReference' in f else 2, f))
all_objs = []
for f in files:
    objs = load(f); byid = {o['m_ObjectId']: o for o in objs}
    all_objs.append((f, objs, byid))
maxver = {}
for f, objs, byid in all_objs:
    for o in objs:
        t = o['m_Type']; maxver[t] = max(maxver.get(t, 0), o.get('m_SGVersion', 0))
T = {}
def node_tpl(short, pred=None):
    full = 'UnityEditor.ShaderGraph.' + short
    for f, objs, byid in all_objs:
        for o in objs:
            if o['m_Type'] == full and o['m_SGVersion'] == maxver[full] and (pred is None or pred(o, byid)):
                return {'node': copy.deepcopy(o), 'slots': [copy.deepcopy(byid[s['m_Id']]) for s in o['m_Slots']], 'src': f.split('/')[-1]}
    raise SystemExit('missing ' + short)
for short in ['TimeNode','SineNode','MultiplyNode','AddNode','SubtractNode','LerpNode','RemapNode','InverseLerpNode','NoiseNode',
              'StepNode','SmoothstepNode','FractionNode','PositionNode','SplitNode','OneMinusNode','SaturateNode','PowerNode','UVNode',
              'FresnelNode','CombineNode','MaximumNode','AbsoluteNode','ClampNode','DivideNode','Vector1Node','NegateNode']:
    T[short] = node_tpl(short)
T['SampleTexture2DNode'] = node_tpl('SampleTexture2DNode', lambda o, b: o.get('m_TextureType') == 0)
def propnode(slot_type):
    return node_tpl('PropertyNode', lambda o, b: b[o['m_Slots'][0]['m_Id']]['m_Type'].endswith(slot_type))
T['PropNode:Vector1'] = propnode('.Vector1MaterialSlot')
T['PropNode:Color'] = propnode('.Vector4MaterialSlot')
T['PropNode:Texture2D'] = propnode('.Texture2DMaterialSlot')
# blocks
for f, objs, byid in all_objs:
    for o in objs:
        if o['m_Type'] == 'UnityEditor.ShaderGraph.BlockNode':
            key = 'Block:' + o['m_SerializedDescriptor']
            if key not in T:
                T[key] = {'node': copy.deepcopy(o), 'slots': [copy.deepcopy(byid[s['m_Id']]) for s in o['m_Slots']], 'src': f.split('/')[-1]}
def first(full, pred=None):
    for f, objs, byid in all_objs:
        for o in objs:
            if o['m_Type'] == full and o.get('m_SGVersion',0) == maxver[full] and (pred is None or pred(o)):
                return copy.deepcopy(o)
    raise SystemExit('missing ' + full)
T['UniversalTarget'] = first('UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget', lambda o: 'm_DisableTint' in o)
T['UniversalLitSubTarget'] = first('UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget')
T['UniversalUnlitSubTarget'] = first('UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget')
T['Prop:Vector1'] = first('UnityEditor.ShaderGraph.Internal.Vector1ShaderProperty')
T['Prop:Color'] = first('UnityEditor.ShaderGraph.Internal.ColorShaderProperty')
T['Prop:Texture2D'] = first('UnityEditor.ShaderGraph.Internal.Texture2DShaderProperty')
# strip noise
for k, v in T.items():
    if isinstance(v, dict) and 'node' in v:
        v['node']['m_Group'] = {'m_Id': ''}
json.dump(T, open('sg_templates.json', 'w'), indent=1)
for k, v in sorted(T.items()):
    if 'node' in v:
        print(k, 'SGv', v['node']['m_SGVersion'], 'slots', [(s['m_Id'], s['m_DisplayName'], s['m_SlotType']) for s in v['slots']], v['src'])
    else:
        print(k, 'SGv', v.get('m_SGVersion'))
