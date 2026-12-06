"""Independent standard-library TCWE v1 producer; never imports the C# codec.

Run with the already bundled Python. Output is a pinned review artifact, not generated
at test runtime. Offsets identify scalar boundaries for adversarial wire tests.
"""
import copy
import hashlib
import json
import pathlib
import struct
import uuid


def integer(n):
    n = int(n)
    size = 1
    while not -(1 << (size * 8 - 1)) <= n < (1 << (size * 8 - 1)):
        size += 1
    data = n.to_bytes(size, "big", signed=True)
    return b"\x03\x01" + struct.pack(">I", size) + data


def produce(v):
    out = bytearray(b"TCWE\x00\x01")
    offsets = {}

    def field(name, tag, body):
        offsets[name] = len(out)
        out.extend(bytes((tag, int(body is not None))))
        if body is not None:
            out.extend(body)

    def guid(name, value):
        field(name, 1, None if value is None else uuid.UUID(value).bytes)

    def text(name, value):
        raw = None if value is None else value.encode("utf-8", errors="strict")
        field(name, 2, None if raw is None else struct.pack(">I", len(raw)) + raw)

    def blob(name, raw):
        field(name, 6, struct.pack(">I", len(raw)) + raw)

    def uint(name, value):
        field(name, 8, struct.pack(">I", value))

    def collection(name, values, factory):
        field(name, 7, struct.pack(">I", len(values)))
        for i, value in enumerate(values):
            item = factory(value)
            offsets[f"{name}.{i}.length"] = len(out)
            out.extend(struct.pack(">I", len(item)))
            offsets[f"{name}.{i}.body"] = len(out)
            out.extend(item)

    for i, value in enumerate(v["Scope"]):
        guid(f"Scope.{i}", value)
    text("Namespace", v["Namespace"])
    text("Key", v["Key"])
    uint("Action", v["Action"])
    for key in ("Source", "Signal", "Fill", "OrderGeneration"):
        guid(key, v[key])
    text("SourceRevision", v["SourceRevision"])
    for key in ("Parent", "Stage", "Position"):
        guid(key, v[key])
    uint("Mode", 1)
    guid("Leg", None)
    guid("Epoch", v["Epoch"])
    text("ProfileId", v["ProfileId"])
    uint("ProfileVersion", v["ProfileVersion"])
    blob("ProfileHash", bytes.fromhex(v["ProfileHash"]))
    collection("Versions", v["Versions"], lambda x: b"\x08\x01" + struct.pack(">I", x["Kind"]) + integer(x["Value"]))
    collection("Facts", v["Facts"], lambda x: b"\x08\x01" + struct.pack(">I", x["Kind"]) +
               b"\x02\x01" + struct.pack(">I", len(x["Revision"].encode("utf-8"))) + x["Revision"].encode("utf-8") +
               b"\x04\x01" + integer(x["Numerator"]) + integer(x["Denominator"]))
    for key in ("Observed", "Deadline"):
        field(key, 5, None if v[key] is None else struct.pack(">q", int(v[key])))
    text("InnerGrammar", v["InnerGrammar"])
    text("WorkGrammar", v["WorkGrammar"])
    for key in ("Capture", "PrivatePlan", "Cumulative"):
        for i, value in enumerate(v[key]):
            field(f"{key}.{i}", 9, struct.pack(">q", value))
    payload = bytes.fromhex(v["Payload"])
    blob("Payload", payload)
    blob("PayloadHash", hashlib.sha256(payload).digest())
    return {"Name": v["Name"], "Input": v, "Hex": out.hex().upper(),
            "Digest": hashlib.sha256(b"TradeCore.WriterEnvelope.SHA256.v1\0" + out).hexdigest().upper(), "Offsets": offsets}


base = {
    "Name": "reduce-null", "Scope": [f"{i:08x}-1122-3344-8899-aabbccddeeff" for i in range(1, 4)],
    "Namespace": "reduce", "Key": "key-1", "Action": 1,
    "Source": "00112233-4455-6677-8899-aabbccddeeff", "Signal": None,
    "Fill": "11223344-5566-7788-99aa-bbccddeeff00", "OrderGeneration": "22334455-6677-8899-aabb-ccddeeff0011",
    "SourceRevision": None, "Parent": "33445566-7788-99aa-bbcc-ddeeff001122", "Stage": None,
    "Position": "44556677-8899-aabb-ccdd-eeff00112233", "Epoch": "55667788-99aa-bbcc-ddee-ff0011223344",
    "ProfileId": "original-profile", "ProfileVersion": 7, "ProfileHash": bytes(range(32)).hex().upper(),
    "Versions": [{"Kind": 1, "Value": "0"}, {"Kind": 3, "Value": "128"}],
    "Facts": [{"Kind": 1, "Revision": "r1", "Numerator": "-1", "Denominator": "3"}],
    "Observed": "0", "Deadline": None, "InnerGrammar": "exact-reduce-fill-v1", "WorkGrammar": None,
    "Capture": [0] * 10, "PrivatePlan": [0] * 10, "Cumulative": [0] * 10,
    "Payload": b"21:exact-reduce-fill-v1\x00\xff".hex().upper(),
}
vectors = [copy.deepcopy(base)]
empty = copy.deepcopy(base)
empty.update(Name="reduce-empty-unicode", SourceRevision="", Namespace="\u00e9\u4e2d\U0001f600\x00", Key="e\u0301",
             Signal=base["Source"], Stage=base["Parent"], Observed="-621355968000000000", Deadline="2534023007999999999")
empty["Facts"] = [{"Kind": 1, "Revision": "\u00e9", "Numerator": "0", "Denominator": "1"},
                  {"Kind": 5, "Revision": "e\u0301", "Numerator": "128", "Denominator": "127"}]
vectors.append(empty)
retention = copy.deepcopy(base)
retention.update(Name="retention-floors", Action=2, Fill=None, Position=None, Stage=base["Parent"],
                 InnerGrammar="PDR-S1", WorkGrammar="PDR-W1", SourceRevision="source-v1", Payload="010000000000000000FF",
                 Capture=[1, 2, 3, 4, 5, 6, 7, 0, 0, 8], PrivatePlan=[2, 3, 4, 5, 6, 7, 8, 1, 1, 9],
                 Cumulative=[3, 4, 5, 6, 7, 8, 9, 2, 1, 10])
vectors.append(retention)
boundary = copy.deepcopy(retention)
boundary.update(Name="retention-boundaries", Namespace="x" * 256, SourceRevision="", ProfileVersion=4294967295,
                Capture=[0] * 9 + [100000], PrivatePlan=[0] * 9 + [100000], Cumulative=[0] * 9 + [100000])
boundary["Versions"] = [{"Kind": 1, "Value": str((1 << 4095) - 1)}]
boundary["Facts"] = [{"Kind": 1, "Revision": "r", "Numerator": str(-(1 << 4095)), "Denominator": "1"}]
vectors.append(boundary)
path = pathlib.Path(__file__).with_name("writer-envelope-v1.json")
path.write_text(json.dumps([produce(v) for v in vectors], ensure_ascii=True, indent=2) + "\n", encoding="utf-8")
print(f"Pinned {len(vectors)} independent vectors in {path.name}")
