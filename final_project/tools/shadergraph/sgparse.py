import json, re, glob, sys, collections
def load(path):
    txt = open(path, encoding='utf-8').read()
    dec = json.JSONDecoder()
    i = 0; objs = []
    while True:
        m = re.compile(r'\S').search(txt, i)
        if not m: break
        o, j = dec.raw_decode(txt, m.start())
        objs.append(o); i = j
    return objs
if __name__ == '__main__':
    # usage: python sgparse.py <Library/PackageCache>  -> daftar tipe node & versinya
    files = glob.glob(sys.argv[1].rstrip('/\\') + '/**/*.shadergraph', recursive=True)
    types = collections.defaultdict(list)
    for f in files:
        for o in load(f):
            types[o.get('m_Type')].append((f, o))
    for t, lst in sorted(types.items()):
        vers = sorted(set(o.get('m_SGVersion') for _, o in lst))
        print(t, len(lst), 'versions', vers)
