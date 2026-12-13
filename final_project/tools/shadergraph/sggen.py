#!/usr/bin/env python3
"""Small Shader Graph (.shadergraph, ShaderGraph 17.x multi-JSON format) writer.

Node/slot/property templates are cloned from real graphs shipped with
com.unity.shadergraph 17.6 (see sg_templates.json), so every object has the
exact fields and m_SGVersion that the Shader Graph importer of Unity 6 expects.
"""
import copy, json, os, uuid

HERE = os.path.dirname(os.path.abspath(__file__))
TEMPLATES = json.load(open(os.path.join(HERE, "sg_templates.json"), encoding="utf-8"))


def new_id():
    return uuid.uuid4().hex


def _vec(v, n):
    if isinstance(v, (int, float)):
        v = [float(v)] * n
    keys = "xyzw"[:n]
    return {k: float(v[i]) for i, k in enumerate(keys)}


class Node:
    def __init__(self, graph, obj, slots):
        self.graph, self.obj, self.slots = graph, obj, slots   # slots: {slotId: slotObj}

    @property
    def id(self):
        return self.obj["m_ObjectId"]

    def slot(self, sid):
        return self.slots[sid]


class Graph:
    def __init__(self, path_in_menu, lit, surface="opaque", alpha_mode=0, render_face=2,
                 cast_shadows=True, zwrite=0, precision=1):
        self.objects = []          # every non-graph object, in write order
        self.nodes, self.props, self.edges = [], [], []
        self.lit = lit
        self.graph = {
            "m_SGVersion": 3, "m_Type": "UnityEditor.ShaderGraph.GraphData", "m_ObjectId": new_id(),
            "m_Properties": [], "m_Keywords": [], "m_Dropdowns": [], "m_CategoryData": [],
            "m_Nodes": [], "m_GroupDatas": [], "m_StickyNoteDatas": [], "m_Edges": [],
            "m_VertexContext": {"m_Position": {"x": 0.0, "y": 0.0}, "m_Blocks": []},
            "m_FragmentContext": {"m_Position": {"x": 0.0, "y": 200.0}, "m_Blocks": []},
            "m_PreviewData": {"serializedMesh": {"m_SerializedMesh": "{\"mesh\":{\"instanceID\":0}}", "m_Guid": ""},
                              "preventRotation": False},
            "m_Path": path_in_menu, "m_GraphPrecision": precision, "m_PreviewMode": 2,
            "m_OutputNode": {"m_Id": ""}, "m_SubDatas": [], "m_ActiveTargets": [],
        }
        self.category = {"m_SGVersion": 0, "m_Type": "UnityEditor.ShaderGraph.CategoryData",
                         "m_ObjectId": new_id(), "m_Name": "", "m_ChildObjectList": []}
        self.graph["m_CategoryData"].append({"m_Id": self.category["m_ObjectId"]})
        # target
        sub = copy.deepcopy(TEMPLATES["UniversalLitSubTarget" if lit else "UniversalUnlitSubTarget"])
        sub["m_ObjectId"] = new_id()
        tgt = copy.deepcopy(TEMPLATES["UniversalTarget"])
        tgt.update({"m_ObjectId": new_id(), "m_ActiveSubTarget": {"m_Id": sub["m_ObjectId"]},
                    "m_SurfaceType": 1 if surface == "transparent" else 0, "m_AlphaMode": alpha_mode,
                    "m_RenderFace": render_face, "m_CastShadows": cast_shadows, "m_ZWriteControl": zwrite,
                    "m_AlphaClip": False})
        self.target, self.subtarget = tgt, sub
        self.graph["m_ActiveTargets"].append({"m_Id": tgt["m_ObjectId"]})
        self.blocks = {}
        vertex = ["VertexDescription.Position", "VertexDescription.Normal", "VertexDescription.Tangent"]
        if lit:
            frag = ["SurfaceDescription.BaseColor", "SurfaceDescription.NormalTS", "SurfaceDescription.Metallic",
                    "SurfaceDescription.Smoothness", "SurfaceDescription.Occlusion", "SurfaceDescription.Emission",
                    "SurfaceDescription.Alpha"]
        else:
            frag = ["SurfaceDescription.BaseColor", "SurfaceDescription.Alpha"]
        for d in vertex:
            self._block(d, self.graph["m_VertexContext"])
        for d in frag:
            self._block(d, self.graph["m_FragmentContext"])

    # ------------------------------------------------------------------ internals
    def _clone(self, tname):
        t = TEMPLATES[tname]
        node = copy.deepcopy(t["node"])
        node["m_ObjectId"] = new_id()
        node["m_Group"] = {"m_Id": ""}
        slots = {}
        node["m_Slots"] = []
        for s in t["slots"]:
            so = copy.deepcopy(s)
            so["m_ObjectId"] = new_id()
            slots[so["m_Id"]] = so
            node["m_Slots"].append({"m_Id": so["m_ObjectId"]})
        return node, slots

    def _register(self, node, slots):
        self.objects.append(node)
        self.objects.extend(slots.values())
        n = Node(self, node, slots)
        return n

    def _block(self, descriptor, ctx):
        node, slots = self._clone("Block:" + descriptor)
        node["m_DrawState"]["m_Position"] = {"serializedVersion": "2", "x": 0.0, "y": 0.0, "width": 0.0, "height": 0.0}
        n = self._register(node, slots)
        self.graph["m_Nodes"].append({"m_Id": node["m_ObjectId"]})
        ctx["m_Blocks"].append({"m_Id": node["m_ObjectId"]})
        self.blocks[descriptor.split(".")[-1]] = n
        return n

    # ------------------------------------------------------------------ public api
    def node(self, tname, x, y, inputs=None, **fields):
        """Add a node cloned from template `tname`. inputs: {slotId: default value}."""
        node, slots = self._clone(tname)
        node["m_DrawState"] = {"m_Expanded": True, "m_Position": {"serializedVersion": "2", "x": float(x), "y": float(y),
                                                                  "width": 180.0, "height": 120.0}}
        node["m_PreviewExpanded"] = False
        node.update(fields)
        for sid, val in (inputs or {}).items():
            s = slots[sid]
            cur = s.get("m_Value")
            if isinstance(cur, dict) and "e00" in cur:          # DynamicValue (matrix) slot
                v = float(val)
                s["m_Value"] = {k: v for k in cur}
            elif isinstance(cur, dict):
                s["m_Value"] = _vec(val, len(cur))
            else:
                s["m_Value"] = float(val)
        n = self._register(node, slots)
        self.nodes.append(n)
        self.graph["m_Nodes"].append({"m_Id": node["m_ObjectId"]})
        return n

    def prop(self, kind, display, ref, value, **extra):
        """kind: float | slider | color | hdr | tex2d"""
        if kind in ("float", "slider"):
            p = copy.deepcopy(TEMPLATES["Prop:Vector1"])
            p["m_Value"] = float(value)
            p["m_FloatType"] = 1 if kind == "slider" else 0
            p["m_RangeValues"] = {"x": float(extra.get("min", 0.0)), "y": float(extra.get("max", 1.0))}
        elif kind in ("color", "hdr"):
            p = copy.deepcopy(TEMPLATES["Prop:Color"])
            r, g, b = value[:3]
            a = value[3] if len(value) > 3 else 1.0
            p["m_Value"] = {"r": float(r), "g": float(g), "b": float(b), "a": float(a)}
            p["m_ColorMode"] = 1 if kind == "hdr" else 0
            p["isMainColor"] = bool(extra.get("main", False))
        elif kind == "tex2d":
            p = copy.deepcopy(TEMPLATES["Prop:Texture2D"])
            p["m_Value"] = {"m_SerializedTexture": "", "m_Guid": ""}
            p["m_DefaultType"] = {"white": 0, "black": 1, "grey": 2, "normal": 3}[value]
            p["isMainTexture"] = bool(extra.get("main", False))
            p["useTilingAndOffset"] = bool(extra.get("tiling", False))
        else:
            raise ValueError(kind)
        p["m_ObjectId"] = new_id()
        p["m_Guid"] = {"m_GuidSerialized": str(uuid.uuid4())}
        p["m_Name"] = display
        p["m_RefNameGeneratedByDisplayName"] = display
        p["m_DefaultReferenceName"] = "_" + "".join(c if c.isalnum() else "_" for c in display)
        p["m_OverrideReferenceName"] = ref
        p["m_Hidden"] = False
        self.objects.append(p)
        self.props.append((kind, p))
        self.graph["m_Properties"].append({"m_Id": p["m_ObjectId"]})
        self.category["m_ChildObjectList"].append({"m_Id": p["m_ObjectId"]})
        return p

    def prop_node(self, p, x, y):
        tname = {"Vector1ShaderProperty": "PropNode:Vector1", "ColorShaderProperty": "PropNode:Color",
                 "Texture2DShaderProperty": "PropNode:Texture2D"}[p["m_Type"].split(".")[-1]]
        n = self.node(tname, x, y, m_Property={"m_Id": p["m_ObjectId"]})
        n.slot(0)["m_DisplayName"] = p["m_Name"]
        n.obj["m_DrawState"]["m_Position"]["height"] = 34.0
        return n

    def connect(self, src, src_slot, dst, dst_slot):
        assert src.slot(src_slot)["m_SlotType"] == 1, (src.obj["m_Type"], src_slot)
        assert dst.slot(dst_slot)["m_SlotType"] == 0, (dst.obj["m_Type"], dst_slot)
        self.edges.append({"m_OutputSlot": {"m_Node": {"m_Id": src.id}, "m_SlotId": src_slot},
                           "m_InputSlot": {"m_Node": {"m_Id": dst.id}, "m_SlotId": dst_slot}})

    def to_block(self, src, src_slot, block):
        self.connect(src, src_slot, self.blocks[block], 0)

    def sticky(self, title, content, x, y, w=300, h=160):
        s = {"m_SGVersion": 0, "m_Type": "UnityEditor.ShaderGraph.StickyNoteData", "m_ObjectId": new_id(),
             "m_Title": title, "m_Content": content, "m_TextSize": 0, "m_Theme": 0,
             "m_Position": {"serializedVersion": "2", "x": float(x), "y": float(y), "width": float(w), "height": float(h)},
             "m_Group": {"m_Id": ""}}
        self.objects.append(s)
        self.graph["m_StickyNoteDatas"].append({"m_Id": s["m_ObjectId"]})

    # ------------------------------------------------------------------ write
    def write(self, path):
        g = self.graph
        g["m_Edges"] = sorted(self.edges, key=lambda e: (e["m_OutputSlot"]["m_Node"]["m_Id"], e["m_OutputSlot"]["m_SlotId"],
                                                          e["m_InputSlot"]["m_Node"]["m_Id"], e["m_InputSlot"]["m_SlotId"]))
        objs = [g, self.category] + self.objects + [self.target, self.subtarget]
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write("\n\n".join(json.dumps(o, indent=4) for o in objs))
            f.write("\n\n")
        return path
