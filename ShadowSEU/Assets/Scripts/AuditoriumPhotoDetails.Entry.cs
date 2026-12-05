using UnityEngine;

namespace ShadowSEU
{
    internal sealed partial class AuditoriumPhotoDetails
    {
        private const string FoyerWood = "Foyer stained wood";
        private const string FoyerMould = "Foyer timber moulding";
        private const string FoyerPanel = "Foyer raised panel";
        private const string FoyerGlass = "Foyer clear glazing";
        private const string FoyerStone = "Foyer stair limestone";
        private const string FoyerPlaster = "Foyer warm white plaster";
        private const string FoyerBorder = "Foyer stone border";
        private const string FoyerTile = "Foyer buff terrazzo";
        private const string FoyerTileAlt = "Foyer rose terrazzo";
        private const string FoyerBrass = "Foyer burnished brass";
        private const string StairWindow = "Stair landing dark glass";
        private const float SideEntryX = 5.20f;
        private const float GroundDoorWidth = 1.38f;

        private void BuildEntrance()
        {
            AddSurface(FoyerWood, new Color(.17f, .111f, .082f), 1f, .10f);
            AddSurface(FoyerMould, new Color(.245f, .157f, .112f), 1f, .10f);
            AddSurface(FoyerPanel, new Color(.21f, .132f, .096f), 1f, .11f);
            AddSurface(FoyerGlass, new Color(.13f, .17f, .15f, .26f));
            AddSurface(FoyerStone, new Color(.56f, .48f, .355f), glow: .15f);
            AddSurface(FoyerPlaster, new Color(.86f, .835f, .76f), glow: .25f);
            AddSurface("Foyer inner plaster", new Color(.46f, .445f, .399f), glow: .035f);
            AddSurface(FoyerBorder, new Color(.12f, .13f, .103f), glow: .09f);
            AddSurface(FoyerTile, new Color(.55f, .425f, .30f), glow: .125f);
            AddSurface(FoyerTileAlt, new Color(.578f, .45f, .338f), glow: .125f);
            AddSurface(FoyerBrass, new Color(.54f, .392f, .18f), glow: .19f);
            AddSurface(StairWindow, new Color(.09f, .135f, .14f), glow: .17f);
            AddSurface("Foyer porcelain", new Color(.065f, .097f, .154f), glow: .17f);
            AddSurface("Foyer porcelain ochre", new Color(.52f, .35f, .14f), glow: .19f);
            AddSurface("Foyer red textile", new Color(.26f, .035f, .057f), 2f, .085f);
            AddSurface("Foyer ceiling light", new Color(.94f, .92f, .84f), glow: .85f);
            AddSurface("Foyer exit backlight", new Color(.09f, .62f, .27f), glow: .70f);

            BuildFoyerFloor();
            BuildFoyerScreen();
            BuildRearDoor();
            BuildStairApproach();
            BuildLeftStair();
            BuildUpperGallery();
        }

        private static Material GlazingMaterial(Mesh mesh, Color color)
        {
            // The shipped transparent shader already accepts vertex tint and alpha.
            var shader = Resources.Load<Shader>("AuditoriumLabel");
            if (shader == null || !shader.isSupported) return null;
            var tint = new Color32[mesh.vertexCount];
            for (int index = 0; index < tint.Length; index++) tint[index] = color;
            mesh.colors32 = tint;
            return new Material(shader) { mainTexture = Texture2D.whiteTexture };
        }

        private void BuildFoyerFloor()
        {
            const float tileWidth = 1.14f;
            const float tileDepth = .91f;
            for (int row = 0; row < 8; row++)
            for (int col = -15; col <= 15; col++)
            {
                float z = -23.77f + tileDepth * (row + .5f);
                float x = tileWidth * col;
                Box((col * 7 + row * 3) % 5 == 0 ? FoyerTileAlt : FoyerTile,
                    x, Floor + .010f, z, tileWidth - .009f, .015f, tileDepth - .009f);
                if ((col + row) % 2 == 0)
                    Box(FoyerBorder, x + tileWidth * .50f, Floor + .019f, z + tileDepth * .50f, .083f, .005f, .083f, 45);
            }
            foreach (float z in new[] { -23.70f, -16.51f })
                Box(FoyerBorder, 0, Floor + .017f, z, 34.8f, .014f, .16f);
            Box("Stone aisle", 0, Floor + .010f, -15.76f, 1.66f, .015f, 1.83f);
        }

        private void BuildFoyerScreen()
        {
            const float z = -18.69f;
            const float aperture = 2.00f;
            const float bottom = Floor + .72f;
            const float head = Floor + 2.86f;
            const float top = Floor + 3.36f;
            foreach (float side in new[] { -1f, 1f })
            {
                for (int bay = 0; bay < 4; bay++)
                {
                    float center = side * (1.03f + 2.78f * bay + 1.39f);
                    if (bay == 1)
                    {
                        const float halfBay = 1.39f;
                        const float halfOpening = GroundDoorWidth * .5f;
                        foreach (float edge in new[] { -1f, 1f })
                        {
                            float panel = center + edge * (halfBay + halfOpening) * .5f;
                            float width = halfBay - halfOpening;
                            FoyerWall("Narrow foyer base panel", FoyerWood, panel, z, width, .25f, Floor, bottom);
                            Collision("Narrow foyer glazing", new Vector3(panel, (bottom + head) * .5f, z),
                                new Vector3(width, head - bottom, .15f));
                            Glazing(panel, z, width - .09f, bottom + .035f, head - .057f);
                            Box(FoyerMould, panel, bottom, z, width, .097f, .27f);
                            for (int rail = 1; rail <= 3; rail++)
                                Box(FoyerMould, panel, Mathf.Lerp(bottom, head, rail / 4f), z, width, .043f, .09f);
                        }
                        DrawSmallDoorFrame(center, z, GroundDoorWidth, head);
                        DrawOpenDoorLeaf(center, side, halfOpening, z, head, true, 1.18f);
                        Glazing(center, z, 2.53f, head + .08f, top - .08f);
                    }
                    else FixedFoyerBay(center, z, 2.48f, bottom, head, top);
                }
                for (int post = 0; post <= 4; post++)
                {
                    float x = side * (1.03f + post * 2.78f);
                    Box(FoyerWood, x, (Floor + top) * .5f, z, .31f, top - Floor, .40f);
                    Box(FoyerMould, x, Floor + .091f, z, .39f, .18f, .46f);
                    Box(FoyerMould, x, top - .078f, z, .36f, .14f, .43f);
                }
                DrawOpenDoorLeaf(0, side, aperture * .5f, z, head, true, .92f);
                FoyerVase(side * 3.91f, z - .51f);
            }

            Box(FoyerWood, 0, head, z, 24.61f, .11f, .25f);
            Box(FoyerMould, 0, top, z, 24.79f, .13f, .38f);
            Glazing(0, z, aperture, head + .08f, top - .08f);
            Box(FoyerWood, 0, (head + top) * .5f, z, .045f, top - head, .08f);
            FoyerWall("Foyer upper wall", FoyerPlaster, 0, z, 24.64f, .31f, top + .04f, 5.46f);
            Box(FoyerPlaster, 0, 5.46f, -21.12f, 26.1f, .11f, 5.74f);
            Box(FoyerPlaster, 0, 5.19f, -22.98f, 26.1f, .09f, .13f);
            Box(FoyerPlaster, 0, 5.23f, -18.90f, 26.1f, .13f, .24f);
            Box(FoyerPlaster, 0, 5.12f, -19.0f, 25.7f, .085f, .16f);
            Box(FoyerPlaster, 0, 4.91f, z - .17f, 25.2f, .085f, .15f);
            Box(FoyerPlaster, 0, 4.69f, z - .172f, 24.8f, .065f, .09f);
            for (int index = -2; index <= 2; index++)
            {
                float x = index * 4.94f;
                Box(FoyerPlaster, x, 5.33f, -21.11f, .18f, .20f, 4.33f);
                Box("Foyer ceiling light", x + 2.46f, 5.37f, -21.09f, 2.18f, .028f, .16f);
                Box(FoyerBorder, x + 2.46f, 4.96f, z - .204f, .61f, .115f, .028f);
            }
        }

        private void FixedFoyerBay(float x, float z, float width, float bottom, float head, float top)
        {
            FoyerWall("Fixed foyer bay", FoyerWood, x, z, width + .32f, .25f, Floor, bottom);
            Collision("Fixed foyer glazing", new Vector3(x, (bottom + head) * .5f, z),
                new Vector3(width + .32f, head - bottom, .18f));
            Box(FoyerMould, x, Floor + .45f, z - .146f, width - .20f, .36f, .055f);
            Box(FoyerPanel, x, Floor + .45f, z - .18f, width - .32f, .255f, .030f);
            Box(FoyerMould, x, bottom, z, width + .28f, .12f, .31f);
            Glazing(x, z, width, bottom + .063f, head - .056f);
            Glazing(x, z, width, head + .055f, top - .064f);
            for (int mullion = -1; mullion <= 1; mullion++)
                Box(FoyerWood, x + mullion * width * .252f, (bottom + head) * .5f, z - .026f,
                    .052f, head - bottom, .098f);
            for (int transom = 1; transom <= 3; transom++)
                Box(FoyerMould, x, Mathf.Lerp(bottom, head, transom / 4f), z - .029f, width, .047f, .086f);
        }

        private void BuildRearDoor()
        {
            const float z = -16.43f;
            const float head = Floor + 2.53f;
            FoyerWall("Hall door header", FoyerPlaster, 0, z, 26.3f, .28f, head, 7.06f);
            float previous = -13.15f;
            foreach (float x in new[] { -SideEntryX, 0f, SideEntryX })
            {
                float width = x == 0 ? 1.70f : GroundDoorWidth;
                float half = width * .5f;
                RearPier(previous, x - half);
                previous = x + half;
                DrawSmallDoorFrame(x, z, width, head);
                if (x == 0) DrawOpenDoorLeaf(x, -1, half, z, head, false, .82f);
                DrawOpenDoorLeaf(x, x < 0 ? -1 : 1, half, z, head, false, x == 0 ? .82f : 1.16f);
                Box(FoyerBorder, x, Floor + .014f, z, width, .019f, .24f);
                Box(FoyerBorder, x, head + .25f, z + .163f, .46f, .16f, .09f);
                Box("Foyer exit backlight", x, head + .25f, z + .220f, .36f, .097f, .024f);
                if (x != 0) Box("Stone aisle", x, Floor + .010f, -16.02f, width, .015f, .74f);
            }
            RearPier(previous, 13.15f);

            void RearPier(float left, float right)
            {
                float center = (left + right) * .5f;
                float width = right - left;
                FoyerWall("Rear auditorium wall pier", FoyerPlaster, center, z, width, .29f, Floor, head);
                Box(FoyerBorder, center, Floor + .11f, z + .167f, width, .22f, .047f);
                Box("Foyer inner plaster", center, 3.55f, z - .149f, width, 3.46f, .015f);
                Box(FoyerWood, center, 1.54f, z - .163f, width, .73f, .033f);
                Box(FoyerMould, center, 1.91f, z - .183f, width, .067f, .047f);
            }
        }

        private void DrawSmallDoorFrame(float x, float z, float width, float head)
        {
            foreach (float side in new[] { -1f, 1f })
                Box(FoyerWood, x + side * (width * .5f + .045f), (Floor + head) * .5f, z,
                    .12f, head - Floor, .37f);
            Box(FoyerWood, x, head, z, width + .18f, .13f, .37f);
        }

        private void DrawOpenDoorLeaf(float doorwayX, float side, float halfOpening, float z, float head,
            bool gridded, float depth)
        {
            const float rail = .058f;
            float centerX = doorwayX + side * (halfOpening - .047f);
            float bottom = Floor + .66f;
            float centerZ = z + depth * .5f + .09f;
            Collision("Open timber door leaf", new Vector3(centerX, (Floor + head) * .5f, centerZ),
                new Vector3(.09f, head - Floor, depth));
            Box(FoyerWood, centerX, Floor + .36f, centerZ, .090f, .70f, depth);
            Box(FoyerPanel, centerX - side * .052f, Floor + .37f, centerZ, .023f, .52f, depth - .14f);
            foreach (float edge in new[] { -1f, 1f })
                Box(FoyerWood, centerX, (bottom + head) * .5f, centerZ + edge * (depth - rail) * .5f,
                    .093f, head - bottom, rail);
            Box(FoyerWood, centerX, head - .06f, centerZ, .093f, .13f, depth);
            if (gridded)
            {
                Box(FoyerMould, centerX, (bottom + head) * .5f, centerZ, .067f, .046f, depth);
                Box(FoyerWood, centerX, (bottom + head) * .5f, centerZ, .061f, head - bottom, .044f);
            }
            PaneAlongX(centerX, centerZ, depth - .12f, bottom, head - .12f);
            Box(FoyerBrass, centerX - side * .056f, Floor + 1.15f, centerZ + depth * .36f, .050f, .45f, .036f);
        }

        private void BuildStairApproach()
        {
            const float approachZ = -19.73f;
            FoyerWall("Stair corridor right wall", FoyerPlaster, -14.10f, -18.68f, 3.30f, .16f, Floor, 4.49f);
            FoyerWall("Stair corridor left wall", FoyerPlaster, -13.6f, -20.79f, 2.08f, .15f, Floor, 4.49f);
            Box(FoyerPlaster, -14.39f, 4.48f, approachZ, 5.19f, .15f, 2.34f);
            Box(FoyerPlaster, -12.22f, 4.26f, approachZ, .21f, .22f, 2.26f);
            Box(FoyerPlaster, -16.26f, 4.72f, approachZ, .15f, 1.11f, 2.26f);
            Box(FoyerPlaster, -17.24f, 4.41f, -19.44f, 2.29f, .067f, 1.82f);
            Box(FoyerPlaster, -16.365f, 4.095f, -20.62f, .14f, 1.19f, 1.04f);
            FoyerWall("Window landing right wall", FoyerPlaster, -17.05f, -18.66f, 2.65f, .158f, Floor, 4.62f);
            Box("Foyer ceiling light", -13.59f, 4.383f, approachZ, .28f, .048f, .28f);
            Box(FoyerBorder, -14.10f, Floor + .09f, -18.775f, 3.25f, .18f, .061f);
            Box(FoyerBorder, -13.61f, Floor + .09f, -20.700f, 2.1f, .18f, .061f);
            FoyerWall("Outer stairwell lining", FoyerPlaster, -18.38f, -21.00f, .105f, 5.15f, Floor, 8.89f);
            LandingWindow(-18.304f, approachZ, 3.39f);

            Box(FoyerWood, -11.55f, Floor + 1.33f, -21.77f, 1.45f, 2.66f, .14f);
            Box(FoyerMould, -11.55f, Floor + 1.67f, -21.676f, 1.04f, 1.24f, .06f);
            Box(FoyerPlaster, -11.55f, Floor + 1.67f, -21.641f, .86f, 1.06f, .02f);
            FoyerWall("Foyer side table", "Foyer red textile", -11.52f, -21.39f, 1.72f, .57f, Floor, Floor + .83f);
        }

        private void LandingWindow(float x, float z, float y)
        {
            Box(FoyerWood, x, y, z, .13f, 1.92f, 1.22f);
            Box(StairWindow, x + .08f, y, z, .035f, 1.70f, 1.0f);
            Box(FoyerMould, x + .105f, y - .93f, z, .21f, .102f, 1.33f);
            Box(FoyerMould, x + .105f, y + .95f, z, .20f, .12f, 1.31f);
            for (int bar = -1; bar <= 1; bar++)
                Box(FoyerWood, x + .114f, y, z + bar * .239f, .055f, 1.71f, .041f);
            for (int bar = -2; bar <= 2; bar++)
                Box(FoyerMould, x + .116f, y + bar * .29f, z, .052f, .036f, 1.03f);
        }

        private void BuildLeftStair()
        {
            const float firstZ = -19.73f;
            const float firstTop = 1.716f;
            const float secondTop = 3.067f;
            const float upperFloor = 7.06f;
            const float southStart = -20.68f;
            const float southEnd = -22.36f;
            const float returnX = -17.22f;

            for (int step = 0; step < 3; step++)
            {
                float x = -13.94f - step * .365f;
                float y = Mathf.Lerp(Floor, firstTop, (step + 1) / 3f);
                StairTread(x, firstZ, y, .371f, 1.87f, y - Floor, true);
            }
            StairTread(-15.56f, firstZ, firstTop, 1.42f, 1.91f, .54f, true);
            FoyerWall("Landing masonry rail", FoyerStone, -14.70f, -20.42f, .20f, .63f, Floor, firstTop + .84f);
            Box(FoyerWood, -14.70f, firstTop + .84f, -20.42f, .29f, .085f, .71f);

            for (int step = 0; step < 7; step++)
            {
                float y = Mathf.Lerp(firstTop, secondTop, (step + 1) / 7f);
                const float treadDepth = (southStart - southEnd) / 7f;
                float z = southStart - (step + .5f) * treadDepth;
                StairTread(-15.55f, z, y, 1.42f, treadDepth + .007f, .27f, false);
                RailCollider(-14.81f, z, treadDepth, Floor, y + .86f);
            }
            SlopedMasonryRail(-14.81f, southEnd, southStart, secondTop + .86f, firstTop + .86f, 1.16f);
            StairTread(-16.48f, -22.71f, secondTop, 3.24f, .75f, .27f, false);
            FoyerWall("Turn landing wall", FoyerPlaster, -16.48f, -23.045f, 3.26f, .12f, Floor, 6.47f);

            // Reach the upper level before the inherited cross-passage threshold.
            const float riseRun = .292f;
            for (int step = 0; step < 20; step++)
            {
                float y = Mathf.Lerp(secondTop, upperFloor, (step + 1) / 20f);
                float z = southEnd + (step + .5f) * riseRun;
                StairTread(returnX, z, y, 1.56f, riseRun + .006f, .28f, false);
                RailCollider(-18.01f, z, riseRun, y - .30f, y + .96f);
            }
            SlopedMasonryRail(-18.01f, southEnd, southEnd + 20 * riseRun, secondTop + .96f, upperFloor + .96f, 1.19f);

            StairTread(-16.94f, -10.90f, upperFloor, 2.10f, 11.24f, .24f, false);
            const float deckEdge = -16.27f;
            const float deckEnd = 18.625f;
            Box("Stage timber", (deckEdge + deckEnd) * .5f, upperFloor - .09f, -19.67f,
                deckEnd - deckEdge, .18f, 6.53f);
            Collision("Rebuilt cross-gallery floor", new Vector3((deckEdge + deckEnd) * .5f, upperFloor - .09f, -19.67f),
                new Vector3(deckEnd - deckEdge, .18f, 6.53f));
            FoyerWall("Stair opening guard", FoyerPlaster, deckEdge + .078f, -19.67f, .154f, 6.53f, upperFloor, upperFloor + .97f);
            Box(FoyerWood, deckEdge + .078f, upperFloor + .97f, -19.67f, .23f, .08f, 6.56f);
            FoyerWall("Upper stair passage inner wall", FoyerPlaster, -15.83f, -10.63f, .12f, 9.68f, upperFloor + .03f, 9.68f);
            Box(FoyerBorder, -15.92f, upperFloor + .11f, -10.63f, .07f, .22f, 9.68f);
            Box(FoyerPlaster, -16.92f, 9.72f, -10.91f, 2.42f, .13f, 10.60f);
            foreach (float z in new[] { -15.32f, -12.61f, -9.9f, -7.19f })
                Box("Foyer ceiling light", -16.91f, 9.631f, z, .30f, .059f, .30f);
        }

        private void StairTread(float x, float z, float top, float width, float depth, float thickness, bool west)
        {
            float y = top - thickness * .5f;
            Box(FoyerStone, x, y, z, width, thickness, depth);
            Collision("Left stair tread", new Vector3(x, y, z), new Vector3(width, thickness, depth));
            float nosingX = west ? x + width * .5f - .034f : x;
            float nosingZ = west ? z : z - depth * .5f + .029f;
            Box(FoyerBorder, nosingX, top + .002f, nosingZ, west ? .028f : width - .065f, .005f, west ? depth - .055f : .023f);
        }

        private void FoyerWall(string label, string material, float x, float z, float w, float depth, float min, float max)
        {
            float y = (min + max) * .5f;
            Box(material, x, y, z, w, max - min, depth);
            Collision(label, new Vector3(x, y, z), new Vector3(w, max - min, depth));
        }

        private void Glazing(float x, float z, float width, float bottom, float top)
        {
            float left = x - width * .5f, right = x + width * .5f;
            surfaces[FoyerGlass].Quad(new Vector3(left, bottom, z), new Vector3(left, top, z),
                new Vector3(right, top, z), new Vector3(right, bottom, z));
        }

        private void PaneAlongX(float x, float z, float width, float bottom, float top)
        {
            float near = z - width * .5f, far = z + width * .5f;
            surfaces[FoyerGlass].Quad(new Vector3(x, bottom, near), new Vector3(x, top, near),
                new Vector3(x, top, far), new Vector3(x, bottom, far));
        }

        private void RailCollider(float x, float z, float run, float low, float high)
        {
            Collision("Stairway masonry rail", new Vector3(x, (low + high) * .5f, z), new Vector3(.12f, high - low, run));
        }

        private void SlopedMasonryRail(float x, float near, float far, float nearY, float farY, float height)
        {
            void Strip(string name, float width, float above, float depth)
            {
                var surface = surfaces[name];
                Vector3 Corner(float side, bool end, float lower) => new Vector3(x + side * width * .5f,
                    (end ? farY : nearY) + above - lower, end ? far : near);
                var a = Corner(-1, false, depth); var b = Corner(1, false, depth);
                var c = Corner(1, false, 0); var d = Corner(-1, false, 0);
                var e = Corner(-1, true, depth); var f = Corner(1, true, depth);
                var g = Corner(1, true, 0); var h = Corner(-1, true, 0);
                surface.Quad(a, d, c, b); surface.Quad(b, c, g, f);
                surface.Quad(f, g, h, e); surface.Quad(e, h, d, a); surface.Quad(d, h, g, c);
            }
            Strip(FoyerPlaster, .12f, 0, height);
            Strip(FoyerWood, .185f, .055f, .072f);
        }

        private void FoyerVase(float x, float z)
        {
            FoyerWall("Porcelain plinth", FoyerWood, x, z, .62f, .61f, Floor, Floor + .17f);
            var profile = new[] { (.22f, .17f), (.28f, .23f), (.31f, .43f), (.30f, .72f), (.25f, .89f),
                (.15f, 1.00f), (.11f, 1.11f), (.105f, 1.25f), (.148f, 1.35f), (.162f, 1.39f), (.135f, 1.41f) };
            const int sides = 30;
            for (int tier = 0; tier < profile.Length - 1; tier++)
            for (int cell = 0; cell < sides; cell++)
            {
                Vector3 Point(int ring, int segment)
                {
                    float angle = segment * 2 * Mathf.PI / sides;
                    var (radius, height) = profile[ring];
                    return new Vector3(x + radius * Mathf.Cos(angle), Floor + height, z + radius * Mathf.Sin(angle));
                }
                bool accent = tier == 1 || tier == 8 || ((tier == 3 || tier == 5) && cell % 5 == 1);
                var surface = surfaces[accent ? "Foyer porcelain ochre" : "Foyer porcelain"];
                surface.Quad(Point(tier, cell), Point(tier + 1, cell), Point(tier + 1, cell + 1), Point(tier, cell + 1));
            }
        }
    }
}
