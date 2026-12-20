using System.Collections.Generic;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// Stages 3-5 reuse the town engine (chewable structures, collapse, credit, occlusion, military) with their own
    /// layouts. The player is scaled into each world (see PlayerCreature.WorldScale) so the same size rules hold:
    ///   3  KESSLER METROPOLIS - a neon megacity: arcologies, megatowers, skyrail docks, Aegis Command.
    ///   4  PLANET DEVOURER   - seen from low orbit: oceans, continents, city sprawls, mountain ranges, defence silos.
    ///   5  THE HUNGERING DARK - a star system: moons, asteroid fields, orbital stations, the Choir's nest.
    /// </summary>
    public sealed partial class Town
    {
        /// <summary>2 Harrowgate, 3 Kessler Metropolis, 4 Planet Devourer, 5 The Hungering Dark.</summary>
        public int Layout { get; private set; } = 2;

        public void BuildLayout(int seed, int layout)
        {
            Layout = layout;
            Build(seed);
        }

        void SetupZones()
        {
            switch (Layout)
            {
                case 3:
                    _suburb = new Zone { Name = "Old Kessler", Primary = Dna.Flesh, Secondary = Dna.Mineral, Tint = Palette.Hex(0x2A2440), Danger = 0.4f };
                    _midtown = new Zone { Name = "Neon Row", Primary = Dna.Volt, Secondary = Dna.Flesh, Tint = Palette.Hex(0x3A1A48), Danger = 0.6f };
                    _downtown = new Zone { Name = "Kessler Financial", Primary = Dna.Mineral, Secondary = Dna.Alloy, Tint = Palette.Hex(0x1E2440), Danger = 0.7f };
                    _plaza = new Zone { Name = "Skyrail Hub", Primary = Dna.Alloy, Secondary = Dna.Volt, Tint = Palette.Hex(0x30284A), Danger = 0.5f };
                    _park = new Zone { Name = "Hanging Gardens", Primary = Dna.Flora, Secondary = Dna.Flesh, Tint = Palette.Hex(0x14382E), Danger = 0.3f, Cover = true };
                    _industrial = new Zone { Name = "Skyrail Docks", Primary = Dna.Alloy, Secondary = Dna.Volt, Tint = Palette.Hex(0x2A2A30), Danger = 0.7f };
                    _base = new Zone { Name = "Aegis Command", Primary = Dna.Alloy, Secondary = Dna.Volt, Tint = Palette.Hex(0x1A2A3A), Danger = 1f };
                    _outskirts = new Zone { Name = "Floodwall", Primary = Dna.Mineral, Secondary = Dna.Flesh, Tint = Palette.Hex(0x14141E), Danger = 0.3f };
                    break;
                case 4:
                    _suburb = new Zone { Name = "Verdant Expanse", Primary = Dna.Flora, Secondary = Dna.Flesh, Tint = Palette.Hex(0x1E3A1E), Danger = 0.3f };
                    _midtown = new Zone { Name = "Coastal Sprawl", Primary = Dna.Flesh, Secondary = Dna.Mineral, Tint = Palette.Hex(0x2A3030), Danger = 0.5f };
                    _downtown = new Zone { Name = "Capital Megacity", Primary = Dna.Mineral, Secondary = Dna.Alloy, Tint = Palette.Hex(0x30302A), Danger = 0.7f };
                    _plaza = new Zone { Name = "Equatorial Spire", Primary = Dna.Volt, Secondary = Dna.Mineral, Tint = Palette.Hex(0x3A3424), Danger = 0.5f };
                    _park = new Zone { Name = "Primeval Forest", Primary = Dna.Flora, Secondary = Dna.Toxin, Tint = Palette.Hex(0x103018), Danger = 0.2f, Cover = true };
                    _industrial = new Zone { Name = "Ashen Highlands", Primary = Dna.Mineral, Secondary = Dna.Volt, Tint = Palette.Hex(0x3A2A20), Danger = 0.6f };
                    _base = new Zone { Name = "Orbital Defence Grid", Primary = Dna.Alloy, Secondary = Dna.Volt, Tint = Palette.Hex(0x24303A), Danger = 1f };
                    _outskirts = new Zone { Name = "World Ocean", Primary = Dna.Flesh, Secondary = Dna.Toxin, Tint = Palette.Hex(0x0A1A30), Danger = 0.3f };
                    break;
                case 5:
                    _suburb = new Zone { Name = "Kuiper Drift", Primary = Dna.Mineral, Secondary = Dna.Void, Tint = Palette.Hex(0x14182A), Danger = 0.4f };
                    _midtown = new Zone { Name = "Shattered Belt", Primary = Dna.Mineral, Secondary = Dna.Volt, Tint = Palette.Hex(0x1A1A24), Danger = 0.6f };
                    _downtown = new Zone { Name = "World Field", Primary = Dna.Volt, Secondary = Dna.Void, Tint = Palette.Hex(0x241A30), Danger = 0.7f };
                    _plaza = new Zone { Name = "Solar Corona", Primary = Dna.Volt, Secondary = Dna.Toxin, Tint = Palette.Hex(0x3A2410), Danger = 0.6f };
                    _park = new Zone { Name = "Nebula Shroud", Primary = Dna.Void, Secondary = Dna.Flora, Tint = Palette.Hex(0x201030), Danger = 0.3f, Cover = true };
                    _industrial = new Zone { Name = "The Spiral Reach", Primary = Dna.Alloy, Secondary = Dna.Volt, Tint = Palette.Hex(0x202830), Danger = 0.7f };
                    _base = new Zone { Name = "The Choir's Nest", Primary = Dna.Void, Secondary = Dna.Volt, Tint = Palette.Hex(0x180A24), Danger = 1f };
                    _outskirts = new Zone { Name = "The Deep Dark", Primary = Dna.Void, Secondary = Dna.Mineral, Tint = Palette.Hex(0x05050A), Danger = 0.3f };
                    break;
            }
        }

        /// <summary>Ground colour per block type for the later layouts (null = Harrowgate's own palette).</summary>
        Color? LayoutGround(BlockType kind) => Layout switch
        {
            3 => kind switch
            {
                BlockType.Park => Palette.Hex(0x163A30), BlockType.Base => Palette.Hex(0x1E2A38), BlockType.Industrial => Palette.Hex(0x26262E),
                BlockType.Plaza => Palette.Hex(0x3A2E50), BlockType.Suburb => Palette.Hex(0x24203A), _ => Palette.Hex(0x1C1C2C),
            },
            4 => kind switch
            {
                BlockType.Park => Palette.Hex(0x14401C), BlockType.Base => Palette.Hex(0x3A3E44), BlockType.Industrial => Palette.Hex(0x4A3424),
                BlockType.Plaza => Palette.Hex(0x5A4A30), BlockType.Suburb => Palette.Hex(0x2A5024), _ => Palette.Hex(0x40442E),
            },
            5 => kind switch
            {
                BlockType.Park => Palette.Hex(0x1A0E2A), BlockType.Base => Palette.Hex(0x14081E), BlockType.Plaza => Palette.Hex(0x2A1808),
                _ => Palette.Hex(0x0C0C14),
            },
            _ => null,
        };

        Color LayoutFloor => Layout switch { 3 => Palette.Hex(0x0E0E18), 4 => Palette.Hex(0x0A2A50), 5 => Palette.Hex(0x020206), _ => Palette.Hex(0x1A1C24) };
        Color LayoutLamp => Layout switch { 3 => Palette.Hex(0xFF3AE0), 4 => Palette.Hex(0xFFE0A0), 5 => Palette.Hex(0x9AB8FF), _ => Palette.Hex(0xFFB45A) };

        void BuildLayoutBlock(int i, int j, BlockType type)
        {
            var ctr = new Vector2(i * Pitch, j * Pitch);
            float q = BlockSize / 4;
            switch (Layout)
            {
                case 3: MetroBlock(ctr, q, type); break;
                case 4: PlanetBlock(ctr, q, type); break;
                case 5: CosmosBlock(ctr, q, type); break;
            }
        }

        // ---------------------------------------------------------------- Stage 3: Kessler Metropolis

        static readonly uint[] Neon = { 0xFF3AE0, 0x3AF0FF, 0xFFE03A, 0x7A3AFF, 0x3AFF9A };

        Color NeonWall() => Color.Lerp(Palette.Hex(0x2A2A3A), Palette.Hex(Neon[_rng.Range(0, Neon.Length)]), 0.18f);

        void MetroBlock(Vector2 ctr, float q, BlockType type)
        {
            switch (type)
            {
                case BlockType.Suburb:   // Old Kessler: dense walk-ups
                    for (int a = -1; a <= 1; a += 2)
                        for (int b = -1; b <= 1; b += 2)
                            AddBuilding("walk-up", ctr + new Vector2(a, b) * q, _rng.Range(9f, 12f), _rng.Range(9f, 12f), _rng.Range(9f, 14f), NeonWall(), Palette.Hex(0x1A1A24), false, 2.2f, 70, Dna.Flesh, 0.75f);
                    break;
                case BlockType.Midtown:  // Neon Row: arcades and capsule hotels
                    AddBuilding("capsule hotel", ctr + new Vector2(-q, 0), _rng.Range(12f, 15f), _rng.Range(22f, 28f), _rng.Range(18f, 26f), NeonWall(), Palette.Hex(0x1A1424), false, 2.9f, 170, Dna.Flesh, 0.9f);
                    AddBuilding("arcade", ctr + new Vector2(q, -q), _rng.Range(11f, 13f), _rng.Range(10f, 12f), _rng.Range(7f, 9f), NeonWall(), Palette.Hex(0x24142A), false, 2.0f, 70, Dna.Volt, 1f);
                    AddBuilding("arcade", ctr + new Vector2(q, q), _rng.Range(11f, 13f), _rng.Range(10f, 12f), _rng.Range(7f, 10f), NeonWall(), Palette.Hex(0x14242A), false, 2.0f, 70, Dna.Volt, 1f);
                    break;
                case BlockType.Downtown: // Kessler Financial: megatowers you have to grow into
                    AddBuilding("megatower", ctr + new Vector2(-q * 0.8f, -q * 0.8f), _rng.Range(14f, 17f), _rng.Range(14f, 17f), _rng.Range(48f, 70f), Palette.Hex(0x30384E), Palette.Hex(0x1A1E2A), false, 3.9f, 300, Dna.Mineral, 0.8f);
                    AddBuilding("tower", ctr + new Vector2(q * 0.9f, q * 0.9f), _rng.Range(12f, 14f), _rng.Range(12f, 14f), _rng.Range(28f, 40f), Palette.Hex(0x3A3450), Palette.Hex(0x1E1A2A), false, 3.2f, 260, Dna.Mineral, 0.8f);
                    AddBuilding("arcade", ctr + new Vector2(q, -q), 10, 10, 8, NeonWall(), Palette.Hex(0x1E1428), false, 2.0f, 70, Dna.Volt, 1f);
                    break;
                case BlockType.Plaza:    // the skyrail hub: one huge arcology
                    AddBuilding("arcology", ctr, 24, 24, 80, Palette.Hex(0x2A3048), Palette.Hex(0x14182A), false, 4.3f, 420, Dna.Alloy, 0.85f);
                    break;
                case BlockType.Park:     // hanging gardens
                    AddBuilding("greenhouse", ctr + new Vector2(0, q), 16, 10, 6, Palette.Hex(0x2A5A4A), Palette.Hex(0x1A3A2A), true, 1.9f, 60, Dna.Flora, 0.6f);
                    for (int k = 0; k < 12; k++) AddTree(ctr + new Vector2(_rng.Range(-15f, 15f), _rng.Range(-15f, 2f)));
                    break;
                case BlockType.Industrial: // skyrail docks
                    AddBuilding("cargo crane", ctr + new Vector2(-q, -q), 6, 6, 26, Palette.Hex(0xC8A03A), Palette.Hex(0x5A4A1A), false, 2.8f, 120, Dna.Alloy, 0.2f);
                    AddBuilding("container stack", ctr + new Vector2(q, -q), 12, 8, 7, Palette.Hex(0x8A3A2A), Palette.Hex(0x3A1A14), false, 2.0f, 80, Dna.Alloy, 0.1f);
                    AddBuilding("fusion plant", ctr + new Vector2(0, q), 22, 12, 12, Palette.Hex(0x3A4A5A), Palette.Hex(0x1A2A3A), false, 3.0f, 260, Dna.Volt, 0.9f);
                    break;
                case BlockType.Base:     // Aegis Command
                    AddBuilding("mech hangar", ctr + new Vector2(0, q), 24, 14, 12, Palette.Hex(0x2A3A4A), Palette.Hex(0x14202A), false, 3.2f, 300, Dna.Alloy, 0.4f);
                    AddBuilding("shield pylon", ctr + new Vector2(-q, -q), 5, 5, 22, Palette.Hex(0x3AB8FF), Palette.Hex(0x1A4A6A), false, 2.4f, 110, Dna.Volt, 1f);
                    AddBuilding("shield pylon", ctr + new Vector2(q, -q), 5, 5, 22, Palette.Hex(0x3AB8FF), Palette.Hex(0x1A4A6A), false, 2.4f, 110, Dna.Volt, 1f);
                    break;
            }
        }

        // ---------------------------------------------------------------- Stage 4: Planet Devourer

        void PlanetBlock(Vector2 ctr, float q, BlockType type)
        {
            switch (type)
            {
                case BlockType.Suburb:   // farmland and towns: lots of small bites
                    for (int k = 0; k < 5; k++)
                        AddBuilding("town", ctr + new Vector2(_rng.Range(-13f, 13f), _rng.Range(-13f, 13f)), _rng.Range(5f, 8f), _rng.Range(5f, 8f), _rng.Range(1.5f, 3f), Palette.Hex(0x8A7A6A), Palette.Hex(0x5A3A2A), true, 1.6f, 45, Dna.Flesh, 0.8f);
                    for (int k = 0; k < 4; k++) AddTree(ctr + new Vector2(_rng.Range(-15f, 15f), _rng.Range(-15f, 15f)));
                    break;
                case BlockType.Midtown:  // coastal sprawl
                    AddBuilding("city sprawl", ctr + new Vector2(-q * 0.6f, 0), _rng.Range(16f, 20f), _rng.Range(18f, 24f), _rng.Range(4f, 6f), Palette.Hex(0x6A6A78), Palette.Hex(0x3A3A44), false, 2.4f, 190, Dna.Flesh, 1f);
                    AddBuilding("port", ctr + new Vector2(q * 1.1f, q), _rng.Range(8f, 11f), _rng.Range(8f, 11f), 3, Palette.Hex(0x4A5A6A), Palette.Hex(0x2A3A4A), false, 1.9f, 80, Dna.Alloy, 0.6f);
                    break;
                case BlockType.Downtown: // capital megacity
                    AddBuilding("megacity", ctr, _rng.Range(26f, 30f), _rng.Range(26f, 30f), _rng.Range(8f, 12f), Palette.Hex(0x707088), Palette.Hex(0x3A3A4A), false, 3.4f, 360, Dna.Mineral, 1f);
                    break;
                case BlockType.Plaza:    // the equatorial space elevator
                    AddBuilding("space elevator", ctr, 8, 8, 90, Palette.Hex(0xC8C8D8), Palette.Hex(0x6A6A7A), false, 4.2f, 400, Dna.Volt, 0.9f);
                    for (int k = 0; k < 4; k++) AddBuilding("city sprawl", ctr + new Vector2(k < 2 ? -q * 1.4f : q * 1.4f, k % 2 == 0 ? -q * 1.4f : q * 1.4f), 9, 9, 4, Palette.Hex(0x6A6A78), Palette.Hex(0x3A3A44), false, 2.2f, 110, Dna.Flesh, 1f);
                    break;
                case BlockType.Park:     // primeval forest
                    for (int k = 0; k < 18; k++) AddTree(ctr + new Vector2(_rng.Range(-15f, 15f), _rng.Range(-15f, 15f)));
                    break;
                case BlockType.Industrial: // mountain ranges: the hardest rock on the planet
                    for (int k = -1; k <= 1; k++)
                    {
                        float h = _rng.Range(18f, 34f);
                        AddBuilding("mountain", ctr + new Vector2(k * 11f, _rng.Range(-6f, 6f)), _rng.Range(9f, 12f), _rng.Range(10f, 14f), h, Palette.Hex(0x6A5A4A), Palette.Hex(0xE8E8F0), true, 2.6f + h * 0.04f, 180 + h * 6, Dna.Mineral, 0f);
                    }
                    break;
                case BlockType.Base:     // planetary defence silos
                    AddBuilding("defence silo", ctr + new Vector2(-q, 0), 8, 8, 14, Palette.Hex(0x5A6A5A), Palette.Hex(0x2A3A2A), false, 2.6f, 140, Dna.Alloy, 0.5f);
                    AddBuilding("defence silo", ctr + new Vector2(q, 0), 8, 8, 14, Palette.Hex(0x5A6A5A), Palette.Hex(0x2A3A2A), false, 2.6f, 140, Dna.Alloy, 0.5f);
                    AddBuilding("command bunker", ctr + new Vector2(0, q * 1.2f), 16, 8, 5, Palette.Hex(0x4A4A3A), Palette.Hex(0x2A2A20), false, 2.2f, 120, Dna.Alloy, 0.3f);
                    break;
            }
        }

        // ---------------------------------------------------------------- Stage 5: The Hungering Dark

        static readonly uint[] PlanetCols = { 0xE07A3A, 0x3A8AE0, 0x6AD05A, 0xE0C87A, 0xC87AE0, 0x5AE0D8, 0xE05A7A, 0xFFB86A };
        Color PlanetCol() => Palette.Hex(PlanetCols[_rng.Range(0, PlanetCols.Length)]);

        void CosmosBlock(Vector2 ctr, float q, BlockType type)
        {
            switch (type)
            {
                case BlockType.Suburb:   // kuiper drift: icy dwarf worlds to gulp
                    for (int k = 0; k < 6; k++) AddOrb("ice world", ctr + new Vector2(_rng.Range(-14f, 14f), _rng.Range(-14f, 14f)), _rng.Range(1.2f, 2.6f), Color.Lerp(Palette.Hex(0xA8D8FF), PlanetCol(), 0.3f), 1.4f, 7, Dna.Mineral, 0.5f);
                    break;
                case BlockType.Midtown:  // the shattered belt: a swarm of little worlds around a ringed planet
                    for (int k = 0; k < 7; k++) AddOrb("dwarf planet", ctr + new Vector2(_rng.Range(-15f, 15f), _rng.Range(-15f, 15f)), _rng.Range(1f, 3.2f), PlanetCol(), 1.3f, 8, Dna.Mineral, 0.5f);
                    AddPlanet("ringed planet", ctr, 4.6f, PlanetCol(), 2.4f, 150, Dna.Mineral, true);
                    break;
                case BlockType.Downtown: // a big world per block: the biggest bites in the system
                    AddPlanet("planet", ctr, _rng.Range(6f, 8.5f), PlanetCol(), 3.6f, 260, Dna.Mineral, _rng.Chance(0.35f));
                    break;
                case BlockType.Plaza:    // a young star and a hot world in its glare
                    AddOrb("star", ctr + new Vector2(0, -q), 5.2f, Palette.Hex(0xFFD86A), 2.6f, 220, Dna.Volt, 3.2f);
                    AddOrb("plasma knot", ctr + new Vector2(0, q), 3.2f, Palette.Hex(0xFF8A3A), 2.4f, 260, Dna.Volt, 2.5f);
                    break;
                case BlockType.Park:     // nebula: soft cover and glowing star-seeds
                    for (int k = 0; k < 14; k++) AddOrb("star seed", ctr + new Vector2(_rng.Range(-15f, 15f), _rng.Range(-15f, 15f)), _rng.Range(0.6f, 1.2f), Palette.Hex(_rng.Chance(0.5f) ? 0xFF6AD8u : 0x6AD8FFu), 0.6f, 8, Dna.Void, 1.8f);
                    break;
                case BlockType.Industrial: // galaxies: whole spirals to swallow, and a gas giant
                    AddGalaxy(ctr + new Vector2(-q, 0), 7.5f, 2.8f, 200);
                    AddPlanet("gas giant", ctr + new Vector2(q, 0), 7f, PlanetCol(), 3.2f, 320, Dna.Volt, true);
                    break;
                case BlockType.Base:     // the nest: void crystals around the Choir's spire
                    AddOrb("void crystal", ctr + new Vector2(-q, -q), 2.4f, Palette.Hex(0x7A3AFF), 2.2f, 160, Dna.Void, 3f);
                    AddOrb("void crystal", ctr + new Vector2(q, -q), 2.4f, Palette.Hex(0x7A3AFF), 2.2f, 160, Dna.Void, 3f);
                    AddBuilding("choir spire", ctr + new Vector2(0, q), 8, 8, 30, Palette.Hex(0x2A1A3A), Palette.Hex(0x7A3AFF), false, 3.4f, 360, Dna.Void, 1f);
                    break;
            }
        }

        /// <summary>A planet: a big orb with a soft glow, sometimes with a ring.</summary>
        void AddPlanet(string kind, Vector2 c, float r, Color col, float req, float value, Dna dna, bool ring)
        {
            AddOrb(kind, c, r, col, req, value, dna, 0.45f);
            if (!ring) return;
            var b = Buildings[Buildings.Count - 1];
            var go = new GameObject("ring"); go.transform.SetParent(b.T, false);
            go.transform.localScale = new Vector3(1.9f, 0.03f, 1.9f);
            go.transform.localRotation = Quaternion.Euler(_rng.Range(8f, 22f), _rng.Range(0f, 360f), 0);
            go.AddComponent<MeshFilter>().sharedMesh = _orbMesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = _bldMat;
            _mpb.Clear(); var rc = Color.Lerp(col, Palette.Hex(0xF0E0C0), 0.6f);
            _mpb.SetColor("_BaseColor", rc); _mpb.SetColor("_EmissionColor", Palette.Hdr(rc, 0.5f)); mr.SetPropertyBlock(_mpb);
        }

        static readonly uint[] GalaxyCols = { 0xFF6AD8, 0x6AD8FF, 0xFFD86A, 0xA86AFF };

        /// <summary>A spiral galaxy: a bright core and glowing arms, flat on the plane. Chewed like a building.</summary>
        void AddGalaxy(Vector2 c, float r, float req, float value)
        {
            var col = Palette.Hex(GalaxyCols[_rng.Range(0, GalaxyCols.Length)]);
            AddOrb("galaxy", c, r * 0.32f, Color.Lerp(col, Color.white, 0.35f), req, value, Dna.Void, 1.6f);
            var b = Buildings[Buildings.Count - 1];
            b.Half = new Vector2(r, r) * 0.7f;
            float spin = _rng.Range(0f, 360f);
            for (int arm = 0; arm < 2; arm++)
                for (int k = 0; k < 16; k++)
                {
                    float u = k / 15f;
                    float a = (spin + arm * 180f) * Mathf.Deg2Rad + u * 4.2f;
                    float d = (0.4f + u * 2.6f);
                    var go = new GameObject("arm"); go.transform.SetParent(b.T, false);
                    go.transform.localPosition = new Vector3(Mathf.Cos(a) * d, -0.6f, Mathf.Sin(a) * d);
                    go.transform.localScale = Vector3.one * Mathf.Lerp(0.55f, 0.18f, u);
                    go.AddComponent<MeshFilter>().sharedMesh = _orbMesh;
                    var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = _bldMat;
                    var cc = Color.Lerp(Color.white, col, 0.3f + u * 0.7f);
                    _mpb.Clear(); _mpb.SetColor("_BaseColor", cc); _mpb.SetColor("_EmissionColor", Palette.Hdr(cc, 1.6f - u)); mr.SetPropertyBlock(_mpb);
                }
        }

        /// <summary>A round body. Small ones (value 20 or less) are swallowed whole like trees; big ones (moons, crystals) are chewed like buildings.</summary>
        void AddOrb(string kind, Vector2 c, float r, Color col, float req, float value, Dna dna, float glow = 0f)
        {
            var go = new GameObject(kind); go.transform.SetParent(transform);
            float y = 0.3f + r;
            go.transform.position = new Vector3(c.x, y, c.y);
            go.transform.localScale = Vector3.one * r;
            go.AddComponent<MeshFilter>().sharedMesh = _orbMesh != null ? _orbMesh : (_orbMesh = MeshKit.Blob(18, 12, Color.white, new Color(0.55f, 0.55f, 0.6f)));
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = _bldMat;
            _mpb.Clear();
            _mpb.SetColor("_BaseColor", col);
            if (glow > 0) _mpb.SetColor("_EmissionColor", Palette.Hdr(col, glow));
            mr.SetPropertyBlock(_mpb);
            bool swallow = value <= 20f;   // instant food must stay tree-sized: everything is worth x55 out here
            float hp = swallow ? 1f : Mathf.Max(30f, r * r * r * 1.6f);
            Buildings.Add(new Building { Kind = kind, T = go.transform, R = mr, C = c, Half = new Vector2(r, r) * 0.8f, H = r * 2, Hp = hp, MaxHp = hp, Req = req, Value = value, Dna = dna, Tree = swallow, Orb = true, Credit = swallow ? null : new StructureCredit(hp) });
        }

        Mesh _orbMesh;

        /// <summary>Stars for the Hungering Dark: a few hundred specks well below the play plane.</summary>
        void AddStarfield(List<Vector3> v, List<Color> c, List<int> t, List<Vector3> n)
        {
            for (int k = 0; k < 420; k++)
            {
                var p = new Vector3(_rng.Range(-Bound - 40, Bound + 40), -2f, _rng.Range(-Bound - 40, Bound + 40));
                float s = _rng.Range(0.15f, 0.5f);
                var col = Color.Lerp(Palette.Hex(0xFFFFFF), Palette.Hex(_rng.Chance(0.5f) ? 0x9AB8FFu : 0xFFD8A0u), _rng.Value);
                MeshKit.AddBox(v, c, t, n, p, new Vector3(s, 0.05f, s), col, col, 1f);
            }
        }
    }
}
