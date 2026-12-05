using UnityEngine;

namespace ShadowSEU
{
    internal sealed partial class AuditoriumPhotoDetails
    {
        private const float GalleryLevel = 7.078f;
        private const float GalleryDoorX = 14.12f;
        private const float GalleryDoorZ = -13.05f;
        private const float GalleryDoorFloor = 7.438f;
        private const float GalleryDoorHeight = 2.26f;
        private const float GalleryDoorOpening = 1.57f;
        private const string GalleryPlaster = "Gallery corridor plaster";
        private const string GalleryStone = "Gallery grey stone";
        private const string CorridorStone = "Gallery corridor stone";
        private const string GalleryUpholstery = "Gallery crimson velvet";
        private const string GalleryMetal = "Gallery seat cast iron";

        private void BuildUpperGallery()
        {
            AddSurface(GalleryPlaster, new Color(.61f, .593f, .554f), glow: .12f);
            AddSurface(GalleryStone, new Color(.31f, .337f, .34f), glow: .105f);
            AddSurface(CorridorStone, new Color(.38f, .359f, .322f), glow: .12f);
            AddSurface(GalleryUpholstery, new Color(.44f, .051f, .09f), 2f, .09f);
            AddSurface(GalleryMetal, new Color(.25f, .28f, .286f), glow: .05f);

            const float south = -18.7f;
            const float north = 18.115f;
            const float top = 10.76f;
            float doorHead = GalleryDoorFloor + GalleryDoorHeight;
            float near = GalleryDoorZ - GalleryDoorOpening * .5f;
            float far = GalleryDoorZ + GalleryDoorOpening * .5f;
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * GalleryDoorX;
                FullCorridorWall(x, south, near, top);
                FullCorridorWall(x, far, north, top);
                FoyerWall("Gallery door lintel", GalleryPlaster, x, GalleryDoorZ, .25f, GalleryDoorOpening, doorHead, top);
                Box(GalleryPlaster, side * 16.36f, 10.43f, (south + north) * .5f, 4.61f, .13f, north - south);
                Box(CorridorStone, side * 15.33f, 7.067f, (south + north) * .5f, 2.15f, .019f, north - south);
                Box(GalleryPlaster, side * 13.38f, 10.84f, -.70f, 2.47f, .04f, 22.0f);
                foreach (float z in new[] { -16.9f, -10.6f, -6.65f, 1.8f, 7.2f, 12.6f, 16.4f })
                    Box("Foyer ceiling light", side * 15.41f, 10.35f, z, .28f, .04f, .55f);

                foreach (float jamb in new[] { near, far })
                    Box(FoyerWood, x, GalleryDoorFloor + GalleryDoorHeight * .5f, jamb, .34f, GalleryDoorHeight, .085f);
                Box(FoyerWood, x, doorHead, GalleryDoorZ, .34f, .12f, GalleryDoorOpening + .11f);
                Box(FoyerBorder, x + side * .17f, doorHead + .19f, GalleryDoorZ, .073f, .13f, .39f);
                Box("Foyer exit backlight", x + side * .21f, doorHead + .19f, GalleryDoorZ, .023f, .079f, .31f);

                GalleryStep(side * 14.552f, GalleryDoorZ, .212f, 1.71f, 7.25f, "Raised gallery approach");
                GalleryStep(side * 14.04f, GalleryDoorZ, .82f, 1.74f, GalleryDoorFloor, "Gallery door landing");
                GalleryStep(side * 13.37f, GalleryDoorZ, .53f, 1.72f, 7.258f, "First gallery stair down");
                Box(GalleryStone, side * 12.05f, GalleryLevel + .007f, GalleryDoorZ, 2.18f, .018f, 1.70f);

                BuildGallerySideSeating(side);
            }

            Box(CorridorStone, -16.10f, 6.97f, -16.015f, 3.51f, .18f, 1.07f);
            Collision("Gallery stair connection", new Vector3(-16.10f, 6.97f, -16.015f), new Vector3(3.51f, .18f, 1.07f));
            FoyerWall("South wall of outer gallery corridor", GalleryPlaster, 0, south, 28.49f, .25f, 7.06f, top);
            Box(FoyerBorder, 0, 7.16f, south - .145f, 28.39f, .20f, .045f);
            Box(GalleryPlaster, 0, 10.43f, -20.84f, 28.49f, .13f, 4.30f);
            FoyerWall("North wall of outer gallery corridor", GalleryPlaster, 0, north, 28.49f, .25f, 7.06f, top);

            for (int row = 0; row < 5; row++)
            {
                float z = -13.7f - row * .94f;
                float y = GalleryLevel + .18f * row;
                Box(GalleryStone, 0, y + .006f, z, 21.85f, .014f, .937f);
                if (row != 0)
                    Box(FoyerBorder, 0, y + .012f, z + .46f, 1.54f, .012f, .041f);
            }
        }

        private void FullCorridorWall(float x, float start, float end, float top)
        {
            float z = (start + end) * .5f;
            FoyerWall("Enclosed gallery corridor wall", GalleryPlaster, x, z, .25f, end - start, 7.06f, top);
            Box(FoyerBorder, x + Mathf.Sign(x) * .146f, 7.164f, z, .042f, .209f, end - start);
        }

        private void GalleryStep(float x, float z, float w, float depth, float top, string name)
        {
            float thickness = top - 7.06f;
            Box(GalleryStone, x, top - thickness * .5f, z, w, thickness, depth);
            Collision(name, new Vector3(x, top - thickness * .5f, z), new Vector3(w, thickness, depth));
            Box(FoyerBorder, x + Mathf.Sign(x) * (w * .5f - .024f), top + .002f, z, .043f, .009f, depth - .045f);
        }

        private void BuildGallerySideSeating(float side)
        {
            const float firstX = 11.99f;
            const float spacing = .58f;
            const float north = 10.34f;
            const float south = -12.02f;
            for (int row = 0; row < 4; row++)
            {
                float x = side * (firstX + row * spacing);
                float y = GalleryLevel + row * .18f;
                if (row == 0)
                    Box(GalleryStone, x, y + .006f, (north + south) * .5f, spacing, .016f, north - south);
                else
                {
                    float height = y - GalleryLevel;
                    Box(GalleryStone, x, y - height * .5f + .007f, (north + south) * .5f, spacing + .004f, height, north - south);
                    Collision("Raked side seating terrace", new Vector3(x, y - height * .5f, (north + south) * .5f),
                        new Vector3(spacing + .004f, height, north - south));
                }

                for (int seat = 0; seat < 25; seat++)
                {
                    float z = -11.18f + seat * .83f;
                    if (seat == 12) continue;
                    float yaw = Mathf.Clamp(Mathf.Atan2(-x, 21f - z) * Mathf.Rad2Deg, -39f, 39f);
                    GallerySeat(x, y, z, yaw);
                }
            }
            Box(GalleryStone, side * 11.60f, GalleryLevel + .007f, (north + south) * .5f, .40f, .017f, north - south);
        }

        private void GallerySeat(float x, float y, float z, float yaw)
        {
            var position = new Vector3(x, y, z);
            var rotation = Quaternion.Euler(0, yaw, 0);
            Vector3 At(float u, float v, float w) => position + rotation * new Vector3(u, v, w);
            void Part(string key, float dx, float dy, float dz, float w, float h, float d)
            {
                Vector3 at = At(dx, dy, dz);
                Box(key, at.x, at.y, at.z, w, h, d, yaw);
            }

            Part(GalleryUpholstery, 0, .415f, .03f, .395f, .105f, .42f);
            var profile = new[] { (-.188f, .39f), (.188f, .39f), (.218f, .69f), (.213f, .85f),
                (.168f, .944f), (.095f, .975f), (-.095f, .975f), (-.168f, .944f), (-.213f, .85f), (-.218f, .69f) };
            var back = surfaces[GalleryUpholstery];
            for (int i = 0; i < profile.Length; i++)
            {
                Vector3 Point(int at, float face)
                {
                    var (u, v) = profile[at % profile.Length];
                    return At(u, v, -.145f - (v - .39f) * .113f + face);
                }
                back.Triangle(At(0, .68f, -.135f), Point(i, .045f), Point(i + 1, .045f));
                back.Triangle(At(0, .68f, -.226f), Point(i + 1, -.045f), Point(i, -.045f));
                back.Quad(Point(i, -.045f), Point(i + 1, -.045f), Point(i + 1, .045f), Point(i, .045f));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Part(GalleryMetal, side * .221f, .31f, -.022f, .045f, .52f, .39f);
                Part(FoyerWood, side * .225f, .595f, .012f, .063f, .055f, .43f);
            }
            var seat = new GameObject("Gallery seat collision");
            seat.transform.SetParent(root, false);
            seat.transform.SetLocalPositionAndRotation(position, rotation);
            var collider = seat.AddComponent<BoxCollider>();
            collider.center = new Vector3(0, .49f, 0);
            collider.size = new Vector3(.47f, .98f, .48f);
        }

        private void BuildGalleryDoors(Shader shader)
        {
            Material SurfaceMaterial(string name, Color color, float finish)
            {
                var material = new Material(shader) { name = name, color = color };
                material.SetFloat("_Finish", finish);
                material.SetFloat("_Glow", .09f);
                materials.Add(material);
                return material;
            }

            var doorWood = SurfaceMaterial("Gallery dark stained leaf", new Color(.094f, .075f, .063f), 1f);
            var handle = SurfaceMaterial("Gallery door handle", new Color(.45f, .30f, .14f), 0);
            const float width = GalleryDoorOpening - .07f;
            const float glassBottom = 1.14f;
            const float glassTop = 1.70f;
            const float left = .51f;
            const float right = .92f;
            var glass = new Mesh { name = "Small gallery door vision panel" };
            glass.vertices = new[] { new Vector3(0, glassBottom, left), new Vector3(0, glassTop, left),
                new Vector3(0, glassTop, right), new Vector3(0, glassBottom, right) };
            glass.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            glass.RecalculateNormals();
            meshes.Add(glass);
            var glazing = GlazingMaterial(glass, new Color(.22f, .26f, .27f, .15f));
            if (glazing != null) materials.Add(glazing);

            foreach (float side in new[] { -1f, 1f })
            {
                var leaf = new GameObject("Gallery door with small vision panel");
                leaf.transform.SetParent(root, false);
                leaf.transform.localPosition = new Vector3(side * GalleryDoorX, GalleryDoorFloor, GalleryDoorZ - width * .5f);
                var collider = leaf.AddComponent<BoxCollider>();
                collider.center = new Vector3(0, GalleryDoorHeight * .5f, width * .5f);
                collider.size = new Vector3(.086f, GalleryDoorHeight, width);
                leaf.AddComponent<AuditoriumGalleryDoor>().Initialize(side, GalleryDoorZ);

                DoorPart(leaf.transform, doorWood, new Vector3(0, glassBottom * .5f, width * .5f),
                    new Vector3(.088f, glassBottom, width));
                DoorPart(leaf.transform, doorWood, new Vector3(0, (GalleryDoorHeight + glassTop) * .5f, width * .5f),
                    new Vector3(.088f, GalleryDoorHeight - glassTop, width));
                DoorPart(leaf.transform, doorWood, new Vector3(0, (glassBottom + glassTop) * .5f, left * .5f),
                    new Vector3(.088f, glassTop - glassBottom, left));
                DoorPart(leaf.transform, doorWood, new Vector3(0, (glassBottom + glassTop) * .5f, (right + width) * .5f),
                    new Vector3(.088f, glassTop - glassBottom, width - right));
                foreach (float face in new[] { -1f, 1f })
                    DoorPart(leaf.transform, handle, new Vector3(face * .072f, 1.03f, width - .17f), new Vector3(.096f, .045f, .134f));
                if (glazing == null) continue;
                var pane = new GameObject("Single transparent vision panel");
                pane.transform.SetParent(leaf.transform, false);
                pane.AddComponent<MeshFilter>().sharedMesh = glass;
                pane.AddComponent<MeshRenderer>().sharedMaterial = glazing;
            }
        }

        private static void DoorPart(Transform parent, Material material, Vector3 point, Vector3 size)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = "Gallery door joinery";
            part.transform.SetParent(parent, false);
            part.transform.localPosition = point;
            part.transform.localScale = size;
            var collider = part.GetComponent<Collider>();
            collider.enabled = false;
            Object.Destroy(collider);
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
