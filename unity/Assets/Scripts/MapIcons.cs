using UnityEngine;

namespace Dopamin
{
    // ---------- 지도 아이콘 ----------
    // 큰 지도(M)에 "어디가 뭔지" 그림으로 보이게 하는 작은 3D 아이콘들.
    // 가방 아이템 그림과 같은 방식(ItemIcons.cs → Thumb)으로 한 번 찍어 둠. 키: it|map:<id>
    //   건물: mine(곡괭이) shop(코인 주머니) lab(플라스크) launch(미사일) lounge(주사위+칩)
    //   지역: ice(얼음 결정) geyser(물방울) shroomf(버섯) wreck(톱니) ruin(기둥) vein(금 덩어리) lava(불꽃) dunes(보물 상자)
    public partial class Game
    {
        public static readonly string[] SiteIconIds = { "mine", "shop", "lab", "launch", "lounge" };
        public static readonly string[] SiteNames = { L.T("광산"), L.T("상인 가게"), L.T("연구소"), L.T("발사 관제실"), L.T("베팅 라운지") };

        Texture MapIcon(string id) { return Thumb(IconPre + "map:" + id); }

        static Color RegionCol(string id)
        {
            switch (id)
            {
                case "ice": return DB.Hex(0x9fdcff);
                case "geyser": return DB.Hex(0x7fe0d0);
                case "shroomf": return DB.Hex(0xc890ff);
                case "wreck": return DB.Hex(0xb4b8c8);
                case "ruin": return DB.Hex(0xe0c080);
                case "vein": return DB.Hex(0xffcc4a);
                case "lava": return DB.Hex(0xff6a3a);
                case "dunes": return DB.Hex(0xf2d890);
            }
            return Color.white;
        }

        static GameObject MP(PrimitiveType p, Transform t, Vector3 pos, Vector3 scale, Vector3 euler, Color c, Color? glow = null)
        {
            var g = Toon.Prim(p, t, pos, scale, c, 0.03f, glow);
            g.transform.localRotation = Quaternion.Euler(euler);
            return g;
        }

        void BuildMapIcon(string id, Transform t)
        {
            Color gold = DB.Hex(0xf2c040), dark = DB.Hex(0x4a3a5a), wood = DB.Hex(0x8a5a3a), steel = DB.Hex(0xb8c2cf), white = DB.Hex(0xfff8f0);
            switch (id)
            {
                case "mine": // 곡괭이
                    MP(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.12f, 0.75f, 0.12f), new Vector3(0, 0, -30f), wood);
                    {
                        var head = new GameObject("head").transform; head.SetParent(t, false);
                        head.localPosition = new Vector3(0.37f, 0.65f, 0); head.localRotation = Quaternion.Euler(0, 0, -30f);
                        MP(PrimitiveType.Capsule, head, new Vector3(-0.32f, -0.06f, 0), new Vector3(0.16f, 0.42f, 0.16f), new Vector3(0, 0, 70f), steel);
                        MP(PrimitiveType.Capsule, head, new Vector3(0.32f, -0.06f, 0), new Vector3(0.16f, 0.42f, 0.16f), new Vector3(0, 0, -70f), steel);
                        MP(PrimitiveType.Cube, head, Vector3.zero, new Vector3(0.24f, 0.22f, 0.22f), Vector3.zero, dark);
                    }
                    break;
                case "shop": // 코인 주머니 + 코인
                    MP(PrimitiveType.Sphere, t, new Vector3(0, -0.1f, 0), new Vector3(1f, 0.9f, 0.9f), Vector3.zero, DB.Hex(0xc8925a));
                    MP(PrimitiveType.Cylinder, t, new Vector3(0, 0.42f, 0), new Vector3(0.36f, 0.12f, 0.36f), Vector3.zero, DB.Hex(0x8a5a3a));
                    MP(PrimitiveType.Sphere, t, new Vector3(0, 0.6f, 0), new Vector3(0.5f, 0.3f, 0.5f), Vector3.zero, DB.Hex(0xc8925a));
                    MP(PrimitiveType.Cylinder, t, new Vector3(0.35f, -0.25f, 0.42f), new Vector3(0.55f, 0.06f, 0.55f), new Vector3(70f, 0, 10f), gold, gold * 0.3f);
                    MP(PrimitiveType.Cylinder, t, new Vector3(-0.38f, -0.42f, 0.38f), new Vector3(0.45f, 0.06f, 0.45f), new Vector3(80f, 0, -20f), gold, gold * 0.3f);
                    break;
                case "lab": // 플라스크 (초록 물약)
                    MP(PrimitiveType.Sphere, t, new Vector3(0, -0.25f, 0), new Vector3(0.95f, 0.85f, 0.95f), Vector3.zero, DB.Hex(0x7dffb0), DB.Hex(0x2a8a50));
                    MP(PrimitiveType.Cylinder, t, new Vector3(0, 0.38f, 0), new Vector3(0.34f, 0.3f, 0.34f), Vector3.zero, DB.Hex(0xdff4ff));
                    MP(PrimitiveType.Cylinder, t, new Vector3(0, 0.7f, 0), new Vector3(0.44f, 0.05f, 0.44f), Vector3.zero, DB.Hex(0xdff4ff));
                    MP(PrimitiveType.Sphere, t, new Vector3(-0.18f, -0.1f, 0.38f), new Vector3(0.16f, 0.16f, 0.1f), Vector3.zero, white, white * 0.6f);
                    MP(PrimitiveType.Sphere, t, new Vector3(0.12f, 1.0f, 0), new Vector3(0.18f, 0.18f, 0.18f), Vector3.zero, DB.Hex(0x7dffb0), DB.Hex(0x2a8a50));
                    break;
                case "launch": IconMissile(t, 0); break;
                case "lounge": // 주사위 + 칩
                    {
                        var d = MP(PrimitiveType.Cube, t, new Vector3(-0.15f, 0.1f, 0), Vector3.one * 0.85f, new Vector3(20f, 35f, 15f), white).transform;
                        Color pip = DB.Hex(0xe8505b);
                        // 앞 3, 위 1, 옆 2
                        for (int i = -1; i <= 1; i++) MP(PrimitiveType.Sphere, d, new Vector3(i * 0.28f, i * 0.28f, -0.5f), Vector3.one * 0.17f, Vector3.zero, pip);
                        MP(PrimitiveType.Sphere, d, new Vector3(0, 0.5f, 0), Vector3.one * 0.2f, Vector3.zero, pip);
                        MP(PrimitiveType.Sphere, d, new Vector3(0.5f, 0.22f, 0.22f), Vector3.one * 0.17f, Vector3.zero, pip);
                        MP(PrimitiveType.Sphere, d, new Vector3(0.5f, -0.22f, -0.22f), Vector3.one * 0.17f, Vector3.zero, pip);
                        MP(PrimitiveType.Cylinder, t, new Vector3(0.5f, -0.45f, 0.3f), new Vector3(0.7f, 0.08f, 0.7f), new Vector3(15f, 0, 0), DB.Hex(0x9b6bff));
                        MP(PrimitiveType.Cylinder, t, new Vector3(0.5f, -0.44f, 0.3f), new Vector3(0.45f, 0.085f, 0.45f), new Vector3(15f, 0, 0), white);
                    }
                    break;
                case "ice": // 얼음 결정 무더기
                    {
                        Color ice = DB.Hex(0xa8e4ff), iceG = DB.Hex(0x3a8ac0);
                        MP(PrimitiveType.Cube, t, new Vector3(0, 0.15f, 0), new Vector3(0.38f, 1.3f, 0.38f), new Vector3(0, 45f, 0), ice, iceG * 0.5f);
                        MP(PrimitiveType.Cube, t, new Vector3(-0.42f, -0.12f, 0.1f), new Vector3(0.3f, 0.85f, 0.3f), new Vector3(0, 45f, 25f), ice, iceG * 0.4f);
                        MP(PrimitiveType.Cube, t, new Vector3(0.42f, -0.18f, 0.05f), new Vector3(0.28f, 0.75f, 0.28f), new Vector3(0, 45f, -28f), ice, iceG * 0.4f);
                        MP(PrimitiveType.Cylinder, t, new Vector3(0, -0.55f, 0), new Vector3(1.3f, 0.08f, 0.9f), Vector3.zero, DB.Hex(0xe8f6ff));
                    }
                    break;
                case "geyser": // 물방울 + 물보라
                    {
                        Color w = DB.Hex(0x6ad8ff), wg = DB.Hex(0x1a6a9a);
                        MP(PrimitiveType.Sphere, t, new Vector3(0, -0.15f, 0), new Vector3(0.9f, 0.9f, 0.9f), Vector3.zero, w, wg * 0.4f);
                        MP(PrimitiveType.Capsule, t, new Vector3(0, 0.35f, 0), new Vector3(0.42f, 0.45f, 0.42f), Vector3.zero, w, wg * 0.4f);
                        MP(PrimitiveType.Sphere, t, new Vector3(0, 0.78f, 0), new Vector3(0.14f, 0.2f, 0.14f), Vector3.zero, w, wg * 0.4f);
                        MP(PrimitiveType.Sphere, t, new Vector3(-0.15f, -0.05f, 0.38f), new Vector3(0.16f, 0.22f, 0.1f), Vector3.zero, white, white * 0.6f);
                        MP(PrimitiveType.Sphere, t, new Vector3(0.6f, 0.4f, 0), Vector3.one * 0.18f, Vector3.zero, w);
                        MP(PrimitiveType.Sphere, t, new Vector3(-0.62f, 0.5f, 0), Vector3.one * 0.14f, Vector3.zero, w);
                    }
                    break;
                case "shroomf": // 빨간 점박이 버섯
                    MP(PrimitiveType.Cylinder, t, new Vector3(0, -0.3f, 0), new Vector3(0.42f, 0.4f, 0.42f), Vector3.zero, DB.Hex(0xfff0dc));
                    MP(PrimitiveType.Sphere, t, new Vector3(0, 0.2f, 0), new Vector3(1.3f, 0.8f, 1.3f), Vector3.zero, DB.Hex(0xe8505b));
                    MP(PrimitiveType.Sphere, t, new Vector3(-0.3f, 0.45f, 0.32f), Vector3.one * 0.22f, Vector3.zero, white);
                    MP(PrimitiveType.Sphere, t, new Vector3(0.3f, 0.5f, 0.2f), Vector3.one * 0.18f, Vector3.zero, white);
                    MP(PrimitiveType.Sphere, t, new Vector3(0.05f, 0.58f, -0.1f), Vector3.one * 0.2f, Vector3.zero, white);
                    MP(PrimitiveType.Sphere, t, new Vector3(0.5f, 0.15f, 0.4f), Vector3.one * 0.15f, Vector3.zero, white);
                    break;
                case "wreck": // 톱니바퀴 + 나사
                    {
                        Color g = DB.Hex(0xa8b0c4);
                        CosBuild.MeshObj(CosBuild.Torus(0.48f, 0.17f), t, Vector3.zero, new Vector3(90, 0, 0), Vector3.one, g, 0.025f);
                        for (int i = 0; i < 8; i++)
                        {
                            float a = i / 8f * Mathf.PI * 2f;
                            MP(PrimitiveType.Cube, t, new Vector3(Mathf.Cos(a) * 0.7f, Mathf.Sin(a) * 0.7f, 0), new Vector3(0.24f, 0.24f, 0.22f), new Vector3(0, 0, a * Mathf.Rad2Deg), g);
                        }
                        MP(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.3f, 0.1f, 0.3f), new Vector3(90, 0, 0), dark);
                    }
                    break;
                case "ruin": // 부서진 기둥
                    {
                        Color st = DB.Hex(0xe0c890), stD = DB.Hex(0xb89a60);
                        MP(PrimitiveType.Cube, t, new Vector3(0, -0.6f, 0), new Vector3(0.9f, 0.18f, 0.9f), Vector3.zero, stD);
                        MP(PrimitiveType.Cylinder, t, new Vector3(0, 0.0f, 0), new Vector3(0.5f, 0.55f, 0.5f), Vector3.zero, st);
                        MP(PrimitiveType.Cube, t, new Vector3(0, 0.62f, 0), new Vector3(0.8f, 0.16f, 0.8f), new Vector3(0, 0, -8f), stD);
                        MP(PrimitiveType.Cube, t, new Vector3(0.6f, -0.45f, 0.3f), new Vector3(0.3f, 0.2f, 0.25f), new Vector3(0, 30f, 0), st);
                    }
                    break;
                case "vein": OreModel("au", t, Vector3.zero, 1f); break;
                case "lava": // 불꽃
                    {
                        Color o = DB.Hex(0xff6a2a), y = DB.Hex(0xffd23a);
                        MP(PrimitiveType.Sphere, t, new Vector3(0, -0.2f, 0), new Vector3(0.95f, 0.95f, 0.95f), Vector3.zero, o, o * 0.6f);
                        MP(PrimitiveType.Capsule, t, new Vector3(0, 0.35f, 0), new Vector3(0.5f, 0.55f, 0.5f), new Vector3(0, 0, 8f), o, o * 0.6f);
                        MP(PrimitiveType.Capsule, t, new Vector3(-0.32f, 0.12f, 0.1f), new Vector3(0.3f, 0.4f, 0.3f), new Vector3(0, 0, 25f), o, o * 0.6f);
                        MP(PrimitiveType.Capsule, t, new Vector3(0.32f, 0.1f, 0.1f), new Vector3(0.28f, 0.36f, 0.28f), new Vector3(0, 0, -25f), o, o * 0.6f);
                        MP(PrimitiveType.Sphere, t, new Vector3(0, -0.2f, 0.25f), new Vector3(0.5f, 0.6f, 0.5f), Vector3.zero, y, y * 0.8f);
                    }
                    break;
                case "dunes": // 보물 상자
                    {
                        Color br = DB.Hex(0xa8683a);
                        MP(PrimitiveType.Cube, t, new Vector3(0, -0.2f, 0), new Vector3(1.2f, 0.6f, 0.75f), new Vector3(0, 25f, 0), br);
                        MP(PrimitiveType.Cylinder, t, new Vector3(0, 0.12f, 0), new Vector3(0.75f, 0.6f, 0.75f), new Vector3(0, 25f, 90f), br);
                        MP(PrimitiveType.Cube, t, new Vector3(0, -0.05f, 0), new Vector3(1.24f, 0.1f, 0.79f), new Vector3(0, 25f, 0), gold, gold * 0.3f);
                        MP(PrimitiveType.Cube, t, new Vector3(0.12f, -0.08f, 0.33f), new Vector3(0.18f, 0.24f, 0.08f), new Vector3(0, 25f, 0), gold, gold * 0.3f);
                        MP(PrimitiveType.Sphere, t, new Vector3(0, -0.6f, 0), new Vector3(1.8f, 0.3f, 1.2f), Vector3.zero, DB.Hex(0xf2d890));
                    }
                    break;
                default: Toon.Prim(PrimitiveType.Sphere, t, Vector3.zero, Vector3.one, Color.white, 0.03f); break;
            }
        }

        // 아이콘 하나 그리기 (그림이 아직 안 찍혔으면 동그라미)
        void MapIconAt(Vector2 p, string id, float size, Color fallback, bool dim = false)
        {
            var tex = MapIcon(id);
            Rect r = new Rect(p.x - size / 2, p.y - size / 2, size, size);
            // 뒤에 동그란 받침 (어두운 테두리) → 어떤 바닥색 위에서도 보이게
            Fill(new Rect(r.x - 3, r.y - 3, size + 6, size + 6), new Color(0.06f, 0.05f, 0.13f, 0.85f), size / 2 + 3);
            Fill(r, new Color(fallback.r, fallback.g, fallback.b, 0.35f), size / 2);
            if (tex != null)
            {
                var old = GUI.color;
                if (dim) GUI.color = new Color(1, 1, 1, 0.45f);
                GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, size - 4, size - 4), tex, ScaleMode.ScaleToFit, true);
                GUI.color = old;
            }
            else Fill(new Rect(p.x - size * 0.22f, p.y - size * 0.22f, size * 0.44f, size * 0.44f), fallback, size * 0.22f);
        }
    }
}
