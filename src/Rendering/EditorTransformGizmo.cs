// Diorama experimental Viewport Transform Gizmo.
// Uses native OpenGL lines (not editor geometry): does not affect GSC/GHG mesh data.
// Coordinates are the selected geometry's existing local scene coordinates.
using System;
using System.Collections.Generic;
using System.Linq;
using Diorama.Editor;
using Diorama.Rendering.Shaders;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Diorama.Rendering
{
    public enum EditorTransformMode { Move, Rotate, Scale }

    public sealed class EditorTransformGizmo
    {
        private readonly SceneController controller;
        public record PoseTarget(EditorScene Scene,Vector3 Pivot,Action Start,Action<EditorTransformMode,Vector3> Apply);
        public volatile PoseTarget? Animation634;
        PoseTarget? drag634;
        public EditorTransformMode Mode { get; private set; } = EditorTransformMode.Move;
        private bool dragging;
        private int activeAxis = -1;
        private int originX, originY;
        private float axisLength;
        private Vector2 dragDirection;
        private Vector3 pivot;
        private List<EditorGeometryObject> dragTargets = new();
        private List<Vector3> startCentres616 = new();
        private List<Vector3> startPositions = new();
        private List<Vector3> startRotations = new();
        private List<Vector3> startScales = new();
        private Shader? shader;
        private int vertexArray, vertexBuffer;
        private const int Segments = 64;

        public EditorTransformGizmo(SceneController sceneController) => controller = sceneController;
        public void SelectMode(EditorTransformMode mode)
        {
            Mode = mode;
            dragging = false;
            activeAxis = -1;
        }

        private List<EditorGeometryObject> GetTargets() => controller.Targets66.Where(g=>g.CanEditTransform && g.IsVisible && g.Parent?.Parent?.IsActive!=false).ToList();
        private bool TryGetSelection(out EditorGeometryObject selected, out Matrix4 view)
        {
            if(Animation634 is {} bone){
                selected=null!;
                view=bone.Scene.SceneTransform*controller.Camera.GetViewMatrix();
                return true;
            }
            var items = GetTargets();
            selected = items.Count > 0 ? items[0] : null!;
            view = Matrix4.Identity;
            if (selected == null) return false;
            view = selected.Parent.SceneOwner.SceneTransform * controller.Camera.GetViewMatrix();
            return true;
        }
        private Vector3 Axis(int index) => index == 0 ? Vector3.UnitX : index == 1 ? Vector3.UnitY : Vector3.UnitZ;
        private Vector4 Color(int index) => index == 0 ? new Vector4(1f, .22f, .25f, 1f)
            : index == 1 ? new Vector4(.25f, 1f, .26f, 1f) : new Vector4(.29f, .58f, 1f, 1f);
        private float GizmoSize(Vector3 center) =>
            Math.Clamp(Vector3.Distance(controller.Camera.Position, center) * .115f, .075f, 4f);
        private static Vector2 Screen(Vector3 point, Matrix4 view, Matrix4 projection, int width, int height)
        {
            Vector4 clip = new Vector4(point, 1f) * view * projection;
            if (clip.W <= 0.000001f) return new Vector2(float.NaN, float.NaN);
            return new Vector2((clip.X / clip.W * .5f + .5f) * width,
                               (1f - (clip.Y / clip.W * .5f + .5f)) * height);
        }
        private static float DistanceToSegment(Vector2 pt, Vector2 a, Vector2 b)
        {
            var seg = b - a;
            float length = seg.LengthSquared;
            if (length < 0.00001f) return float.MaxValue;
            float t = Math.Clamp(Vector2.Dot(pt - a, seg) / length, 0f, 1f);
            return (pt - (a + seg * t)).Length;
        }
        private Vector3 Circle(int axis, float angle)
        {
            float c = MathF.Cos(angle), s = MathF.Sin(angle);
            return axis switch
            {
                0 => new Vector3(0f, c, s),
                1 => new Vector3(c, 0f, s),
                _ => new Vector3(c, s, 0f)
            };
        }
        public bool BeginDrag(int x, int y, int width, int height)
        {
            if (!TryGetSelection(out var selected, out var view)) return false;
            var p = Animation634?.Pivot ?? selected?.HandleCentre616() ?? Vector3.Zero;
            var middle = Screen(p, view, controller.Camera.Projection, width, height);
            if (!float.IsFinite(middle.X) || !float.IsFinite(middle.Y)) return false;
            var mouse = new Vector2(x, y);
            float size = GizmoSize(p);
            float best = 11f;
            int pickedAxis = -1;
            Vector2 pickedDirection = Vector2.UnitX;
            for (int axis = 0; axis < 3; axis++)
            {
                if (Mode == EditorTransformMode.Rotate)
                {
                    var last = Screen(p + Circle(axis, 0) * size, view, controller.Camera.Projection, width, height);
                    for (int k = 1; k <= Segments; k++)
                    {
                        var next = Screen(p + Circle(axis, k * (2f * MathF.PI / Segments)) * size,
                                          view, controller.Camera.Projection, width, height);
                        float d = DistanceToSegment(mouse, last, next);
                        if (d < best)
                        {
                            best = d;
                            pickedAxis = axis;
                            var tang = next - last;
                            pickedDirection = tang.LengthSquared > 0.0001f ? tang.Normalized() : Vector2.UnitX;
                        }
                        last = next;
                    }
                }
                else
                {
                    var end = Screen(p + Axis(axis) * size, view, controller.Camera.Projection, width, height);
                    float d = DistanceToSegment(mouse, middle, end);
                    if (d < best)
                    {
                        best = d;
                        pickedAxis = axis;
                        var v = end - middle;
                        pickedDirection = v.LengthSquared > .0001f ? v.Normalized() : Vector2.UnitX;
                    }
                }
            }
            if (pickedAxis < 0) return false;
            activeAxis = pickedAxis;
            dragDirection = pickedDirection;
            dragging = true;
            originX = x;
            originY = y;
            pivot = p;
            axisLength = size;
            drag634=Animation634;
            if(drag634!=null){dragTargets.Clear();drag634.Start();return true;}
            dragTargets = GetTargets();
            startCentres616 = dragTargets.Select(g => g.HandleCentre616()).ToList();
            startPositions = dragTargets.Select(g => g.Position).ToList();
            startRotations = dragTargets.Select(g => g.Rotation).ToList();
            startScales = dragTargets.Select(g => g.Scale).ToList();
            return true;
        }
        public bool IsDragging => dragging;
        public void Drag(int x, int y, int width, int height)
        {
            if (!dragging || activeAxis < 0 || (drag634==null && dragTargets.Count == 0)) return;
            var deltaPixels = new Vector2(x - originX, y - originY);
            float pixels = Vector2.Dot(deltaPixels, dragDirection);
            if (!TryGetSelection(out var sel, out var view)) { EndDrag(); return; }
            var p0 = Screen(pivot, view, controller.Camera.Projection, width, height);
            var p1 = Screen(pivot + Axis(activeAxis) * axisLength, view,
                            controller.Camera.Projection, width, height);
            float screenLength = Math.Max(18f, (p1 - p0).Length);
            float worldDelta = pixels / screenLength * axisLength;
            var axis = Axis(activeAxis);
            if(drag634!=null){
                if(Animation634!=null)drag634.Apply(Mode,axis*(Mode==EditorTransformMode.Move?worldDelta:Mode==EditorTransformMode.Rotate?pixels*.008f:pixels/screenLength));
                return;
            }
            for (int i = 0; i < dragTargets.Count; i++)
            {
                var g = dragTargets[i];
                if (Mode == EditorTransformMode.Move)
                {
                    g.Position = startPositions[i] + axis * worldDelta;
                }
                else if (Mode == EditorTransformMode.Rotate)
                {
                    var r = startRotations[i];
                    // OpenTK's Vector3 Euler angles are in radians.
                    r += axis * (pixels * .008f);
                    g.Rotation = r;
                }
                else
                {
                    var s = startScales[i];
                    s += axis * (pixels / screenLength);
                    s.X = Math.Max(.001f, s.X);
                    s.Y = Math.Max(.001f, s.Y);
                    s.Z = Math.Max(.001f, s.Z);
                    g.Scale = s;
                }
                if (Mode != EditorTransformMode.Move && g.Parent.SceneOwner.OriginalScene.CharacterData.Count > 0)
                {
                    // Rotate/scale character pieces about their visible centre, not the feet.
                    g.Position = startPositions[i];
                    g.Position += startCentres616[i] - g.HandleCentre616();
                }
            }
        }
        public void EndDrag()
        {
            if (dragging && dragTargets.Count > 0)
            {
                var targets = dragTargets.ToArray();
                var previousPosition = startPositions.ToArray();
                var previousRotation = startRotations.ToArray();
                var previousScale = startScales.ToArray();
                var currentPosition = targets.Select(g => g.Position).ToArray();
                var currentRotation = targets.Select(g => g.Rotation).ToArray();
                var currentScale = targets.Select(g => g.Scale).ToArray();
                bool changed = false;
                for (int i = 0; i < targets.Length; ++i)
                    if (previousPosition[i] != currentPosition[i] ||
                        previousRotation[i] != currentRotation[i] ||
                        previousScale[i] != currentScale[i]) { changed = true; break; }
                if (changed)
                    ((Diorama.Editor.EditorV6History?)controller.GetType().GetProperty("HistoryV6")?.GetValue(controller))?.Record(
                        () => { for (int i=0;i<targets.Length;++i) {
                            targets[i].Position=previousPosition[i];
                            targets[i].Rotation=previousRotation[i];
                            targets[i].Scale=previousScale[i]; } },
                        () => { for (int i=0;i<targets.Length;++i) {
                            targets[i].Position=currentPosition[i];
                            targets[i].Rotation=currentRotation[i];
                            targets[i].Scale=currentScale[i]; } });
            }
            dragging = false;
            activeAxis = -1;
            dragTargets.Clear();drag634=null;
        }
        public void Draw()
        {
            if (!TryGetSelection(out var selected, out var view)) return;
            if (shader == null)
            {
                shader = new Shader("editortransform.vert", "editortransform.frag");
                vertexArray = GL.GenVertexArray();
                vertexBuffer = GL.GenBuffer();
                GL.BindVertexArray(vertexArray);
                GL.BindBuffer(BufferTarget.ArrayBuffer, vertexBuffer);
                GL.EnableVertexAttribArray(0);
                GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 3 * sizeof(float), 0);
                GL.BindVertexArray(0);
            }
            shader.Use();
            shader.SetMatrix4("projection", controller.Camera.Projection);
            shader.SetMatrix4("view", view);
            GL.Disable(EnableCap.DepthTest);
            GL.LineWidth(3f);
            Vector3 center = Animation634?.Pivot ?? selected?.HandleCentre616() ?? Vector3.Zero;
            float size = GizmoSize(center);
            for (int axis = 0; axis < 3; axis++)
            {
                shader.SetVector4("Color", Color(axis));
                var verts = new List<float>();
                if (Mode == EditorTransformMode.Rotate)
                {
                    for (int k = 0; k < Segments; k++)
                    {
                        Append(verts, center + Circle(axis, k * MathF.PI * 2f / Segments) * size);
                        Append(verts, center + Circle(axis, (k + 1) * MathF.PI * 2f / Segments) * size);
                    }
                }
                else
                {
                    var end = center + Axis(axis) * size;
                    Append(verts, center);
                    Append(verts, end);
                    // Minimal arrow or scale handle at the tip.
                    var tangent = axis == 0 ? Vector3.UnitY : Vector3.UnitX;
                    float thickness = size * .12f;
                    if (Mode == EditorTransformMode.Move)
                    {
                        Append(verts, end); Append(verts, end - Axis(axis) * thickness + tangent * thickness * .5f);
                        Append(verts, end); Append(verts, end - Axis(axis) * thickness - tangent * thickness * .5f);
                    }
                    else
                    {
                        Append(verts, end + tangent * thickness); Append(verts, end - tangent * thickness);
                        var other = axis == 2 ? Vector3.UnitY : Vector3.UnitZ;
                        Append(verts, end + other * thickness); Append(verts, end - other * thickness);
                    }
                }
                DrawLines(verts);
            }
            GL.LineWidth(1f);
            GL.Enable(EnableCap.DepthTest);
        }
        private static void Append(List<float> output, Vector3 p)
        {
            output.Add(p.X); output.Add(p.Y); output.Add(p.Z);
        }
        private void DrawLines(List<float> positions)
        {
            var data = positions.ToArray();
            GL.BindVertexArray(vertexArray);
            GL.BindBuffer(BufferTarget.ArrayBuffer, vertexBuffer);
            GL.BufferData(BufferTarget.ArrayBuffer, data.Length * sizeof(float), data, BufferUsageHint.DynamicDraw);
            GL.DrawArrays(PrimitiveType.Lines, 0, data.Length / 3);
            GL.BindVertexArray(0);
        }
    }
}
