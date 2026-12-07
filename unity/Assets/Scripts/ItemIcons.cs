using UnityEngine;

namespace Dopamin
{
    // ---------- 가방·단축칸 아이템 그림 ----------
    // 꾸미기 상점처럼 작은 3D 모델을 만들어 RenderTexture 로 한 번 찍고 (GameCosShop.cs 의 Thumb/RenderThumb),
    // IMGUI 칸에 그림으로 붙임. 처음 보일 때 한 프레임 늦게 찍히고, 그 전엔 옛 색 네모를 그림.
    //  키: drill → 지금 낀 드릴 스킨(꾸미기 아이템 그림 그대로) · shovel · veh:hover/rover/jet/beacon
    //      ore:cu/ag/au/sap/eme/dia/rare/met/stone · scanner(유성 스캐너) · target(지정 공격 표식)
    public partial class Game
    {
        const string IconPre = "it|";

        Texture ItemIcon(string id)
        {
            if (id == null) return null;
            if (id == "drill") return Thumb(me != null ? me.look.drill : "drill_base");
            if (id.StartsWith("veh:") && me != null) return Thumb(IconPre + id + "|" + me.race.id); // 탈것은 내 종족 색이 들어감
            return Thumb(IconPre + id);
        }
        Texture OreIcon(string k) { return Thumb(IconPre + "ore:" + k); }

        // 그림 한 칸 그리기: 그림이 아직 없으면 색 네모 + 글자 (옛 모양)
        void DrawIcon(Rect r, Texture tex, Color fallback, string glyph)
        {
            if (tex != null) { GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit, true); return; }
            Fill(r, fallback, r.width * 0.3f);
            if (!string.IsNullOrEmpty(glyph))
                GUI.Label(r, "<color=#2a1700><b>" + glyph + "</b></color>", new GUIStyle(sCenter) { fontSize = Mathf.Max(8, Mathf.RoundToInt(r.height * 0.55f)) });
        }

        // RenderThumb 이 부름. 이 키의 모델을 root 아래에 만듦 (카메라는 위에서 비스듬히 봄)
        void BuildItemIcon(string key, Transform root)
        {
            var t = new GameObject("in").transform; t.SetParent(root, false);
            string[] parts = key.Split('|');
            string id = parts[0];
            if (id.StartsWith("veh:"))
            {
                string vid = id.Substring(4);
                RaceDef race = parts.Length > 1 ? DB.Race(parts[1]) : null;
                Color pc = race != null ? race.col : DB.Hex(0x9b6bff);
                if (vid == "beacon") { IconBeacon(t); return; }
                t.localRotation = Quaternion.Euler(0, vid == "jet" ? 200f : 0f, 0);
                BuildVehicleShape(vid, pc, t);
                return;
            }
            if (id.StartsWith("ore:")) { IconOre(id.Substring(4), t); return; }
            switch (id)
            {
                case "shovel": IconShovel(t); break;
                case "scanner": IconScanner(t); break;
                case "target": IconTarget(t); break;
                default: Toon.Prim(PrimitiveType.Sphere, t, Vector3.zero, Vector3.one, Color.white, 0.03f); break;
            }
        }

        // ----- 도구 -----
        static void IconShovel(Transform root)
        {
            var t = new GameObject("s").transform; t.SetParent(root, false);
            t.localRotation = Quaternion.Euler(0, 0, -35f);
            Color wood = DB.Hex(0x8a5a3a), steel = DB.Hex(0xb8c2cf), dark = DB.Hex(0x5a6070);
            Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.32f, 0), new Vector3(0.09f, 0.5f, 0.09f), wood, 0.03f);
            // D 손잡이
            CosBuild.MeshObj(CosBuild.Torus(0.14f, 0.04f), t, new Vector3(0, 0.98f, 0), new Vector3(90, 0, 0), new Vector3(1.1f, 1f, 1f), wood, 0.025f);
            Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, -0.2f, 0), new Vector3(0.15f, 0.07f, 0.15f), dark, 0.025f);
            // 삽날: 둥근 방패 모양
            Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0, -0.52f, 0.0f), new Vector3(0.56f, 0.7f, 0.14f), steel, 0.035f, steel * 0.12f);
            Toon.Prim(PrimitiveType.Sphere, t, new Vector3(-0.1f, -0.42f, 0.06f), new Vector3(0.1f, 0.22f, 0.04f), Color.white, 0f, Color.white * 0.8f);
        }

        static void IconBeacon(Transform t)
        {
            Color purple = DB.Hex(0xb9a6ff), dark = DB.Hex(0x3a3450);
            Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.08f, 0), new Vector3(0.7f, 0.08f, 0.7f), dark, 0.03f);
            Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.5f, 0), new Vector3(0.12f, 0.38f, 0.12f), DB.Hex(0xa4adbb), 0.025f);
            Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0, 1.08f, 0), Vector3.one * 0.5f, purple, 0.03f, purple * 0.7f);
            CosBuild.MeshObj(CosBuild.Torus(0.45f, 0.045f), t, new Vector3(0, 1.08f, 0), new Vector3(70, 0, 20), Vector3.one, Color.white, 0f, DB.Hex(0xe8e0ff));
            Toon.Prim(PrimitiveType.Sphere, t, new Vector3(-0.1f, 1.18f, 0.18f), Vector3.one * 0.12f, Color.white, 0f, Color.white);
        }

        static void IconScanner(Transform t)
        {
            Color body = DB.Hex(0x3fb8a8), dark = DB.Hex(0x1e3a44), glow = DB.Hex(0x7dffb0);
            Toon.Prim(PrimitiveType.Cube, t, Vector3.zero, new Vector3(0.7f, 0.95f, 0.22f), body, 0.035f);
            Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.12f, 0.11f), new Vector3(0.52f, 0.46f, 0.03f), dark, 0f);
            CosBuild.MeshObj(CosBuild.Torus(0.14f, 0.018f), t, new Vector3(0, 0.12f, 0.13f), new Vector3(90, 0, 0), Vector3.one, glow, 0f, glow);
            Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0.08f, 0.18f, 0.13f), Vector3.one * 0.07f, DB.Hex(0xff5a2a), 0f, DB.Hex(0xff8a4a));
            Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0, -0.28f, 0.11f), new Vector3(0.16f, 0.16f, 0.05f), DB.Hex(0xffd23c), 0.015f, DB.Hex(0x806010));
            Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0.24f, 0.68f, 0), new Vector3(0.04f, 0.22f, 0.04f), DB.Hex(0xa4adbb), 0.015f);
            Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0.24f, 0.92f, 0), Vector3.one * 0.12f, DB.Hex(0xff5a6a), 0.015f, DB.Hex(0xff5a6a) * 0.7f);
        }

        static void IconTarget(Transform t)
        {
            Color red = DB.Hex(0xe8505b), white = DB.Hex(0xfff4f4);
            CosBuild.MeshObj(CosBuild.Torus(0.62f, 0.09f), t, Vector3.zero, new Vector3(90, 0, 0), Vector3.one, red, 0.025f, red * 0.3f);
            CosBuild.MeshObj(CosBuild.Torus(0.38f, 0.08f), t, Vector3.zero, new Vector3(90, 0, 0), Vector3.one, white, 0.02f, white * 0.2f);
            Toon.Prim(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(0.28f, 0.28f, 0.14f), red, 0.02f, red * 0.4f);
            for (int i = 0; i < 4; i++)
            {
                var b = Toon.Prim(PrimitiveType.Cube, t, Quaternion.Euler(0, 0, i * 90f) * new Vector3(0, 0.78f, 0), new Vector3(0.08f, 0.3f, 0.08f), red, 0.02f);
                b.transform.localRotation = Quaternion.Euler(0, 0, i * 90f);
            }
        }

        // ----- 광석: 종류마다 모양이 다르게 -----
        // ----- 맵 위 광석 모델: 아이콘과 같은 모양 (황무지 광석, 노천 광맥 보석, 유성 덩이) -----
        // size = 옛 네모 한 변 길이쯤. 돌리기/크기 바꾸기는 돌려준 Transform 에 하면 됨
        public static Transform OreModel(string k, Transform parent, Vector3 pos, float size)
        {
            var root = new GameObject("ore_" + k).transform;
            root.SetParent(parent, false);
            root.position = pos;
            var inner = new GameObject("shape").transform;
            inner.SetParent(root, false);
            inner.localScale = Vector3.one * size * 1.05f;
            if (!RawOre(k, inner)) IconOre(k, inner, true);
            return root;
        }

        // 땅에서 캐는 원석: 바위 덩이에 광석이 박혀 삐죽 나옴 (괴·컷 보석은 가방 그림에만)
        static bool RawOre(string k, Transform t)
        {
            var o = DB.Ore(k);
            Color c = o != null ? o.col : Color.white;
            Color rock = DB.Hex(0x8a7a70), rockD = DB.Hex(0x5e504c);
            switch (k)
            {
                case "cu": Boulder(t, rock); Lump(t, new Vector3(0.22f, 0.22f, 0.3f), 0.26f, c); Lump(t, new Vector3(-0.28f, 0.12f, 0.26f), 0.2f, c * 1.08f); Lump(t, new Vector3(0.05f, 0.4f, -0.1f), 0.22f, c * 0.95f);
                    Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0.3f, 0.36f, 0.38f), Vector3.one * 0.08f, DB.Hex(0x5fd0a0), 0.01f); return true;
                case "ag": Boulder(t, DB.Hex(0xa49c98)); Lump(t, new Vector3(0.2f, 0.25f, 0.3f), 0.18f, c); Lump(t, new Vector3(-0.22f, 0.32f, 0.18f), 0.14f, c); Lump(t, new Vector3(0.0f, 0.05f, 0.42f), 0.12f, c); Lump(t, new Vector3(-0.05f, 0.45f, -0.12f), 0.15f, c);
                    IconSparkle(t, new Vector3(0.28f, 0.45f, 0.38f), 0.1f); return true;
                case "au": Boulder(t, rockD); Lump(t, new Vector3(0.18f, 0.28f, 0.28f), 0.22f, c); Lump(t, new Vector3(-0.25f, 0.2f, 0.25f), 0.17f, c); Lump(t, new Vector3(0.02f, 0.47f, -0.05f), 0.16f, c); Lump(t, new Vector3(0.32f, 0.02f, 0.3f), 0.12f, c);
                    IconSparkle(t, new Vector3(-0.1f, 0.55f, 0.3f), 0.13f); IconSparkle(t, new Vector3(0.4f, 0.3f, 0.35f), 0.08f); return true;
                case "sap": Boulder(t, rockD); Crystal(t, new Vector3(0, 0.2f, 0.05f), new Vector3(0, 0, 8), 0.16f, 0.5f, c); Crystal(t, new Vector3(0.2f, 0.15f, 0.12f), new Vector3(20, 0, -30), 0.11f, 0.35f, c * 1.1f); Crystal(t, new Vector3(-0.2f, 0.15f, 0.1f), new Vector3(-10, 0, 35), 0.12f, 0.38f, c * 0.9f); return true;
                case "eme": Boulder(t, rock); Crystal(t, new Vector3(0, 0.2f, 0), new Vector3(0, 0, -5), 0.13f, 0.62f, c); Crystal(t, new Vector3(0.18f, 0.15f, 0.12f), new Vector3(15, 0, -25), 0.1f, 0.42f, c * 1.1f); Crystal(t, new Vector3(-0.17f, 0.16f, -0.05f), new Vector3(-5, 0, 28), 0.09f, 0.36f, c * 0.9f); return true;
                case "dia": Boulder(t, DB.Hex(0x4a4454)); Crystal(t, new Vector3(0, 0.2f, 0.05f), new Vector3(0, 0, 4), 0.14f, 0.48f, c); Crystal(t, new Vector3(0.2f, 0.14f, 0.1f), new Vector3(20, 0, -32), 0.09f, 0.3f, DB.Hex(0xbfefff)); Crystal(t, new Vector3(-0.18f, 0.15f, 0.14f), new Vector3(-12, 0, 30), 0.1f, 0.34f, DB.Hex(0xd8f8ff));
                    IconSparkle(t, new Vector3(0.25f, 0.75f, 0.2f), 0.14f); IconSparkle(t, new Vector3(-0.35f, 0.5f, 0.25f), 0.09f); return true;
            }
            return false;
        }
        static void Boulder(Transform t, Color c)
        {
            CosBuild.MeshObj(CosBuild.Facet(CosBuild.Gem(0.55f, 0.38f)), t, Vector3.zero, new Vector3(0, 15, 6), new Vector3(1f, 0.8f, 0.95f), c, 0.035f);
            CosBuild.MeshObj(CosBuild.Facet(CosBuild.Gem(0.3f, 0.25f)), t, new Vector3(-0.38f, -0.1f, -0.15f), new Vector3(0, 50, -12), Vector3.one, c * 0.9f, 0.03f);
        }
        static void Lump(Transform t, Vector3 p, float r, Color c)
        {
            CosBuild.MeshObj(CosBuild.Facet(CosBuild.Gem(r, r * 0.85f)), t, p, new Vector3(r * 300f, r * 500f, r * 200f), Vector3.one, c, 0.025f, c * 0.25f);
        }
        // 육각 결정: 기둥 + 뾰족 끝
        static void Crystal(Transform t, Vector3 p, Vector3 euler, float r, float h, Color c)
        {
            var piv = new GameObject("crystal").transform; piv.SetParent(t, false);
            piv.localPosition = p; piv.localRotation = Quaternion.Euler(euler);
            CosBuild.MeshObj(CosBuild.Facet(CosBuild.Cone(r, r * 0.9f, h, 6)), piv, Vector3.zero, Vector3.zero, Vector3.one, c, 0.025f, c * 0.35f);
            CosBuild.MeshObj(CosBuild.Facet(CosBuild.Cone(r * 0.9f, 0f, r * 1.4f, 6)), piv, new Vector3(0, h, 0), Vector3.zero, Vector3.one, c * 1.1f, 0.025f, c * 0.4f);
        }

        // 유성 덩이 / 떨어지는 유성: 어두운 바위 + 빛나는 용암 금
        public static void MeteorRock(Transform t, float size, bool glowCore)
        {
            Color rock = DB.Hex(0x4a3036), lava = DB.Hex(0xff5a2a);
            CosBuild.MeshObj(CosBuild.Facet(CosBuild.Gem(0.6f, 0.5f)), t, Vector3.zero, new Vector3(12, 25, 10), new Vector3(1f, 0.9f, 1f) * size, rock, 0.035f, glowCore ? DB.Hex(0x3a0a00) : (Color?)null);
            CosBuild.MeshObj(CosBuild.Facet(CosBuild.Gem(0.4f, 0.36f)), t, new Vector3(0.32f, 0.18f, -0.1f) * size, new Vector3(-30, 60, 20), Vector3.one * size, rock * 1.15f, 0.03f);
            Vector3[] spots = { new Vector3(0.18f, 0.2f, 0.36f), new Vector3(-0.22f, 0.02f, 0.38f), new Vector3(0.02f, -0.18f, 0.4f), new Vector3(0.36f, -0.05f, 0.25f), new Vector3(-0.1f, 0.34f, 0.2f),
                                new Vector3(-0.2f, 0.1f, -0.38f), new Vector3(0.15f, -0.15f, -0.4f), new Vector3(-0.4f, -0.05f, 0.05f) };
            for (int i = 0; i < spots.Length; i++)
                Toon.Prim(PrimitiveType.Sphere, t, spots[i] * size, new Vector3(0.14f, 0.1f, 0.08f) * (i < 2 ? 1.2f : 0.85f) * size, lava, 0f, DB.Hex(0xffa040));
        }

        static void IconOre(string k, Transform t, bool world = false)
        {
            var o = DB.Ore(k);
            Color c = o != null ? o.col : Color.white;
            switch (k)
            {
                case "stone": // 회색 조약돌 두 개 (꽝)
                    CosBuild.MeshObj(CosBuild.Facet(CosBuild.Gem(0.55f, 0.38f)), t, Vector3.zero, new Vector3(0, 20, 8), new Vector3(1f, 0.85f, 0.9f), c, 0.035f);
                    CosBuild.MeshObj(CosBuild.Facet(CosBuild.Gem(0.28f, 0.22f)), t, new Vector3(0.5f, -0.18f, 0.25f), new Vector3(0, 50, -10), Vector3.one, c * 0.85f, 0.03f);
                    break;
                case "cu": // 울퉁불퉁 구리 원석 덩이
                    {
                        Color em = c * 0.12f;
                        CosBuild.MeshObj(CosBuild.Facet(CosBuild.Gem(0.5f, 0.42f)), t, Vector3.zero, new Vector3(10, 15, 20), Vector3.one, c, 0.035f, em);
                        CosBuild.MeshObj(CosBuild.Facet(CosBuild.Gem(0.36f, 0.34f)), t, new Vector3(0.38f, 0.18f, 0.08f), new Vector3(-20, 40, -15), Vector3.one, c * 1.08f, 0.03f, em);
                        CosBuild.MeshObj(CosBuild.Facet(CosBuild.Gem(0.32f, 0.3f)), t, new Vector3(-0.36f, 0.16f, 0.06f), new Vector3(15, 70, 30), Vector3.one, c * 0.92f, 0.03f, em);
                        Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0.1f, 0.3f, 0.32f), Vector3.one * 0.1f, DB.Hex(0x5fd0a0), 0.01f); // 녹청 점
                        break;
                    }
                case "ag": // 은괴 하나
                    IconIngot(t, Vector3.zero, c);
                    break;
                case "au": // 금괴 세 개 쌓기
                    IconIngot(t, new Vector3(-0.42f, 0, 0), c);
                    IconIngot(t, new Vector3(0.42f, 0, 0), c);
                    IconIngot(t, new Vector3(0, 0.31f, 0), c);
                    break;
                case "sap": // 타원 컷 파란 보석
                    CosBuild.MeshObj(CosBuild.Facet(CosBuild.Gem(0.5f, 0.68f)), t, Vector3.zero, new Vector3(0, 30, 12), new Vector3(0.85f, 1f, 0.7f), c, 0.03f, c * 0.35f);
                    IconSparkle(t, new Vector3(-0.25f, 0.45f, 0.4f), 0.16f);
                    break;
                case "eme": // 팔각 에메랄드 컷
                    CosBuild.MeshObj(CosBuild.Facet(CosBuild.Cone(0.42f, 0.42f, 0.7f, 8)), t, new Vector3(0, -0.35f, 0), new Vector3(0, 22.5f, 0), new Vector3(1f, 1f, 0.62f), c, 0.03f, c * 0.3f);
                    CosBuild.MeshObj(CosBuild.Facet(CosBuild.Cone(0.42f, 0.28f, 0.14f, 8)), t, new Vector3(0, 0.35f, 0), new Vector3(0, 22.5f, 0), new Vector3(1f, 1f, 0.62f), c * 1.1f, 0.03f, c * 0.35f);
                    CosBuild.MeshObj(CosBuild.Facet(CosBuild.Cone(0.42f, 0.28f, 0.14f, 8)), t, new Vector3(0, -0.35f, 0), new Vector3(180, 22.5f, 0), new Vector3(1f, 1f, 0.62f), c * 0.9f, 0.03f, c * 0.3f);
                    t.localRotation = Quaternion.Euler(0, 0, -18f);
                    IconSparkle(t, new Vector3(0.28f, 0.45f, 0.3f), 0.14f);
                    break;
                case "dia": // 브릴리언트 컷 다이아 (위 왕관 + 아래 뾰족)
                    {
                        Color em = DB.Hex(0x9ff4ff) * 0.35f;
                        CosBuild.MeshObj(CosBuild.Facet(CosBuild.Cone(0.62f, 0.38f, 0.24f, 8)), t, Vector3.zero, new Vector3(0, 22.5f, 0), Vector3.one, c, 0.03f, em);
                        CosBuild.MeshObj(CosBuild.Facet(CosBuild.Cone(0.62f, 0f, 0.72f, 8)), t, Vector3.zero, new Vector3(180, 22.5f, 0), Vector3.one, DB.Hex(0xbfefff), 0.03f, em);
                        t.localRotation = Quaternion.Euler(-12f, 0, 0);
                        IconSparkle(t, new Vector3(0.38f, 0.32f, 0.3f), 0.18f);
                        IconSparkle(t, new Vector3(-0.45f, -0.25f, 0.3f), 0.1f);
                        break;
                    }
                case "rare": // 별빛석: 빛나는 분홍 별
                    CosBuild.MeshObj(CosBuild.Star(5, 0.62f, 0.28f, 0.3f), t, Vector3.zero, new Vector3(0, -15, 0), Vector3.one, c, 0.03f, c * 0.6f);
                    CosBuild.MeshObj(CosBuild.Star(5, 0.18f, 0.08f, 0.1f), t, new Vector3(0.55f, 0.5f, 0.1f), new Vector3(0, 0, 15), Vector3.one, DB.Hex(0xfff0a0), 0.015f, DB.Hex(0xfff0a0) * 0.8f);
                    CosBuild.MeshObj(CosBuild.Star(5, 0.12f, 0.05f, 0.08f), t, new Vector3(-0.58f, -0.42f, 0.1f), new Vector3(0, 0, -10), Vector3.one, DB.Hex(0xb9a6ff), 0.015f, DB.Hex(0xb9a6ff) * 0.8f);
                    break;
                case "met": // 운석: 어두운 바위에 빛나는 금
                    {
                        MeteorRock(t, 1f, false);
                        // 떨어질 때 꼬리 (그림에만)
                        if (!world) CosBuild.MeshObj(CosBuild.Cone(0.32f, 0f, 0.7f, 10), t, new Vector3(0.55f, 0.55f, -0.2f), new Vector3(0, 0, -45), Vector3.one, DB.Hex(0xffb84d), 0f, DB.Hex(0xff8a3a));
                        break;
                    }
                default:
                    CosBuild.MeshObj(CosBuild.Facet(CosBuild.Gem(0.5f, 0.5f)), t, Vector3.zero, Vector3.zero, Vector3.one, c, 0.03f, c * 0.3f);
                    break;
            }
        }

        // 사다리꼴 괴 (네모 원뿔대를 옆으로 늘림)
        static void IconIngot(Transform t, Vector3 p, Color c)
        {
            var piv = new GameObject("ingot").transform; piv.SetParent(t, false);
            piv.localPosition = p + new Vector3(0, -0.15f, 0); piv.localScale = new Vector3(1.35f, 1f, 0.8f); // 돌린 다음 늘려야 직사각형
            CosBuild.MeshObj(CosBuild.Facet(CosBuild.Cone(0.4f, 0.3f, 0.3f, 4)), piv, Vector3.zero, new Vector3(0, 45f, 0), Vector3.one, c, 0.03f, c * 0.22f);
            Toon.Prim(PrimitiveType.Cube, t, p + new Vector3(-0.08f, 0.16f, 0.05f), new Vector3(0.3f, 0.02f, 0.06f), Color.white, 0f, Color.white * 0.7f);
        }

        static void IconSparkle(Transform t, Vector3 p, float s)
        {
            CosBuild.MeshObj(CosBuild.Star(4, s, s * 0.25f, s * 0.2f), t, p, Vector3.zero, Vector3.one, Color.white, 0f, Color.white);
        }
    }
}
