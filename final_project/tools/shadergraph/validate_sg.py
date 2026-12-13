#!/usr/bin/env python3
"""Structural validation of .shadergraph files (multi-JSON)."""
import sys, collections
from sgparse import load

KNOWN_TYPES = None


def validate(path, ref_types):
    objs = load(path)
    errs = []
    gd = objs[0]
    if gd["m_Type"] != "UnityEditor.ShaderGraph.GraphData":
        errs.append("first object is not GraphData")
    byid = {}
    for o in objs:
        if o["m_ObjectId"] in byid:
            errs.append("duplicate id " + o["m_ObjectId"])
        byid[o["m_ObjectId"]] = o
        if o["m_Type"] not in ref_types:
            errs.append("unknown type " + o["m_Type"])
        elif o.get("m_SGVersion") not in ref_types[o["m_Type"]]:
            errs.append("version %s not seen for %s" % (o.get("m_SGVersion"), o["m_Type"]))
    def ref(r, what):
        if r["m_Id"] not in byid:
            errs.append("dangling %s ref %s" % (what, r["m_Id"]))
            return None
        return byid[r["m_Id"]]
    nodes = [ref(n, "node") for n in gd["m_Nodes"]]
    props = [ref(p, "prop") for p in gd["m_Properties"]]
    for c in gd["m_CategoryData"]:
        cat = ref(c, "category")
        for ch in cat["m_ChildObjectList"]:
            ref(ch, "category child")
    for b in gd["m_VertexContext"]["m_Blocks"] + gd["m_FragmentContext"]["m_Blocks"]:
        ref(b, "block")
    for t in gd["m_ActiveTargets"]:
        tg = ref(t, "target")
        ref(tg["m_ActiveSubTarget"], "subtarget")
    slots_of = {}
    for n in nodes:
        if n is None:
            continue
        m = {}
        for s in n["m_Slots"]:
            so = ref(s, "slot")
            if so is not None:
                if so["m_Id"] in m:
                    errs.append("duplicate slot id %s in %s" % (so["m_Id"], n["m_Type"]))
                m[so["m_Id"]] = so
        slots_of[n["m_ObjectId"]] = m
        if n["m_Type"].endswith("PropertyNode"):
            p = ref(n["m_Property"], "property of node")
            if p is not None and p not in props:
                errs.append("property node points to property not in m_Properties")
    incoming = collections.Counter()
    adj = collections.defaultdict(set)
    for e in gd["m_Edges"]:
        o, i = e["m_OutputSlot"], e["m_InputSlot"]
        on, inn = o["m_Node"]["m_Id"], i["m_Node"]["m_Id"]
        if on not in slots_of or inn not in slots_of:
            errs.append("edge to unknown node"); continue
        so = slots_of[on].get(o["m_SlotId"]); si = slots_of[inn].get(i["m_SlotId"])
        if so is None or si is None:
            errs.append("edge to unknown slot"); continue
        if so["m_SlotType"] != 1 or si["m_SlotType"] != 0:
            errs.append("edge direction wrong %s -> %s" % (so["m_DisplayName"], si["m_DisplayName"]))
        incoming[(inn, i["m_SlotId"])] += 1
        adj[on].add(inn)
    for k, v in incoming.items():
        if v > 1:
            errs.append("input slot has %d edges: %s" % (v, k))
    # cycle check
    state = {}
    def dfs(u):
        state[u] = 1
        for w in adj[u]:
            if state.get(w) == 1:
                errs.append("cycle"); return
            if w not in state:
                dfs(w)
        state[u] = 2
    for u in list(adj):
        if u not in state:
            dfs(u)
    # every non-block node should reach a block (no dead nodes)
    blocks = {b["m_Id"] for b in gd["m_VertexContext"]["m_Blocks"] + gd["m_FragmentContext"]["m_Blocks"]}
    reach = set(blocks)
    changed = True
    while changed:
        changed = False
        for u, ws in adj.items():
            if u not in reach and ws & reach:
                reach.add(u); changed = True
    dead = [byid[n["m_Id"]]["m_Type"].split(".")[-1] for n in gd["m_Nodes"] if n["m_Id"] not in reach]
    if dead:
        errs.append("nodes not feeding any block: %s" % dead)
    refs = [p.get("m_OverrideReferenceName") or p.get("m_DefaultReferenceName") for p in props if p]
    dup = [r for r, c in collections.Counter(refs).items() if c > 1]
    if dup:
        errs.append("duplicate property reference names %s" % dup)
    return objs, errs, refs


if __name__ == "__main__":
    # usage: python validate_sg.py <file.shadergraph> [...]  [--cache <Library/PackageCache>]
    import glob, json, os
    args = sys.argv[1:]
    cache = None
    if "--cache" in args:
        i = args.index("--cache"); cache = args[i + 1]; del args[i:i + 2]
    ref_types = collections.defaultdict(set)
    files = glob.glob(os.path.join(cache, "**", "*.shadergraph"), recursive=True) if cache else []
    for f in files:
        for o in load(f):
            ref_types[o['m_Type']].add(o.get('m_SGVersion'))
    if not files:
        # tanpa PackageCache: tipe & versi diambil dari template (Shader Graph 17.6)
        here = os.path.dirname(os.path.abspath(__file__))
        for t in json.load(open(os.path.join(here, "sg_templates.json"), encoding="utf-8")).values():
            for o in ([t.get("node")] if isinstance(t, dict) else []) + (t.get("slots", []) if isinstance(t, dict) else []):
                if isinstance(o, dict) and "m_Type" in o:
                    ref_types[o["m_Type"]].add(o.get("m_SGVersion"))
        for path in args:
            for o in load(path):   # objek non-node (graph, target, kategori, properti) dianggap valid
                if o["m_Type"] not in ref_types and not o["m_Type"].endswith("Node"):
                    ref_types[o["m_Type"]].add(o.get("m_SGVersion"))
    ref_types["UnityEditor.ShaderGraph.StickyNoteData"].add(0)
    ok = True
    for path in args:
        objs, errs, refs = validate(path, ref_types)
        print("%s: %d objects, %d properties %s" % (os.path.basename(path), len(objs), len(refs), refs))
        for e in errs:
            print("   ERROR", e); ok = False
    sys.exit(0 if ok else 1)
