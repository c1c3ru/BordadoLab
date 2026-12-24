"""Read a synthetic BordadoLab DST with the independent pyembroidery reader."""
import argparse
from pathlib import Path

import pyembroidery as pe


def verify(path: Path) -> None:
    raw = path.read_bytes()
    assert len(raw) >= 515 and (len(raw) - 512) % 3 == 0
    assert raw[-3:] == b"\x00\x00\xf3", "end record"
    pattern = pe.read_dst(str(path), {"trim_at": 1_000_000, "clipping": False})
    # pyembroidery coordinates use 0.1 mm and screen Y-down.
    events = [(int(x), -int(y), c & pe.COMMAND_MASK) for x, y, c in pattern.stitches]
    stitches = [(x,y) for x,y,c in events if c == pe.STITCH]
    assert stitches == [(-20,30),(10,30),(10,10),(300,-120),(320,-120),(320,-100)], stitches
    assert all(c in (pe.STITCH, pe.JUMP, pe.END) for _,_,c in events), events
    assert events[-1] == (320,-100,pe.END), events[-1]
    assert events[0][2] == pe.JUMP and events[0][:2] == (-20,30)
    assert events[4][2] == pe.JUMP and events[6] == (300,-120,pe.JUMP), events
    assert sum(c == pe.JUMP for _,_,c in events) == 4
    prev = (0,0)
    for x,y,c in events:
        assert abs(x-prev[0]) <= 121 and abs(y-prev[1]) <= 121
        prev = (x,y)
    fields = {line[:2]: int(line[3:].replace(" ", "")) for line in raw[:512].decode("ascii").split("\r")
              if line[:2] in {"ST","CO","+X","-X","+Y","-Y","AX","AY"}}
    assert fields == {"ST":10,"CO":0,"+X":320,"-X":20,"+Y":30,"-Y":120,"AX":320,"AY":-100},fields
    print("DST independent read: 6 stitches, 4 jumps, 1 end; coordinates, bounds and header verified.")


def verify_decorations(path: Path) -> None:
    """Check synthetic DST events, not the physical interpretation of a device code."""
    raw = path.read_bytes()
    assert raw.startswith(b"LA:TESTE-ADORNOS") and raw.endswith(b"\x00\x00\xf3")
    assert len(raw) == 512 + 14 * 3 and b"ST:     13\r" in raw[:512]
    pattern = pe.read_dst(str(path), {"trim_at": 1_000_000, "clipping": False})
    events = [(x, -y, c & pe.COMMAND_MASK) for x, y, c in pattern.stitches]
    expected = [
        (12, 23, pe.JUMP), (12, 23, pe.STITCH), (12, 23, pe.SEQUIN_MODE),
        (12, 12, pe.SEQUIN_EJECT), (12, 1, pe.STITCH), (12, 1, pe.SEQUIN_MODE),
        (31, 12, pe.JUMP), (31, 12, pe.STITCH), (31, 12, pe.SEQUIN_MODE),
        (42, 12, pe.SEQUIN_EJECT), (42, 12, pe.SEQUIN_EJECT),
        (53, 12, pe.STITCH), (53, 12, pe.SEQUIN_MODE), (53, 12, pe.END),
    ]
    assert events == expected, events
    print("Decoration DST independent read: 14 events, 2 centers, 4 toggles, codes 1 and 2 verified.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("fixture", type=Path)
    fixture = parser.parse_args().fixture
    verify(fixture)
    verify_decorations(Path(str(fixture) + ".adornos.dst"))
