using System.Numerics;
using System.Runtime.Intrinsics;

namespace RayTracingMethod
{
    public struct Vector
    {
        public double X, Y, Z;
        public Vector(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static Vector operator +(Vector a, Vector b) => new Vector(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vector operator -(Vector a, Vector b) => new Vector(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vector operator *(Vector a, double k) => new Vector(a.X * k, a.Y * k, a.Z * k);
        public static Vector operator *(double k, Vector a) => a * k;
        public static Vector operator /(Vector a, double k) => new Vector(a.X / k, a.Y / k, a.Z / k);
        public double Dot(Vector b) => X * b.X + Y * b.Y + Z * b.Z;
        public double Length() => Math.Sqrt(X * X + Y * Y + Z * Z);
        public Vector Normalize()
        {
            double l = Length();
            if (l == 0) 
                return new Vector(0, 0, 0);
            return this / l;
        }
        public Vector Cross(Vector v)
        {
            return new Vector(Y * v.Z - Z * v.Y, Z * v.X - X * v.Z, X * v.Y - Y * v.X);
        }
    }

    public struct Ray
    {
        public Vector Origin;
        public Vector Direction;
        public Ray(Vector o, Vector d) { Origin = o; Direction = d.Normalize(); }
    }

    public class Sphere
    {
        public Vector Center;
        public double Radius;
        public Color Color;

        public Sphere(Vector c, double r, Color color) { Center = c; Radius = r; Color = color; }

        public bool Intersect(Ray ray, out double t)
        {
            t = double.PositiveInfinity;
            Vector oc = ray.Origin - Center;
            double a = ray.Direction.Dot(ray.Direction);
            double b = 2.0 * oc.Dot(ray.Direction);
            double c = oc.Dot(oc) - Radius * Radius;
            double discriminant = b * b - 4 * a * c;
            if (discriminant < 0) 
                return false;
            double sqrtD = Math.Sqrt(discriminant);
            double t0 = (-b - sqrtD) / 2 * a;
            double t1 = (-b + sqrtD) / 2 * a;
            const double EPS = 1e-6;
            if (t0 > EPS) 
            { 
                t = t0; 
                return true; 
            }
            if (t1 > EPS) 
            { 
                t = t1; 
                return true; 
            }
            return false;
        }
    }

    public class Camera
    {
        public Vector Position;
        public Vector Forward;
        public Vector Up;
        public Vector Right;
        public double Fov;

        public Camera(Vector pos, Vector lookAt, Vector up, double fovDeg)
        {
            Position = pos;
            Forward = (lookAt - pos).Normalize();
            Right = Forward.Cross(up).Normalize();
            Up = Right.Cross(Forward).Normalize();
            Fov = fovDeg;
        }
    }

    public class Light
    {
        public Vector Position;
        public double Intensity;
        public Light(Vector p, double intensity = 1.0) { Position = p; Intensity = intensity; }
    }

    public class MainForm : Form
    {
        private PictureBox pictureBox;
        private NumericUpDown nudSphereX, nudSphereY, nudSphereZ, nudRadius;
        private Button btnRender, btnSave;
        private NumericUpDown nudLightX, nudLightY, nudLightZ;
        private ComboBox cbColor;
        private Label lblStatus;

        private Sphere sphere;
        private Light light;
        private Camera camera;
        private int width = 640, height = 480;

        public MainForm()
        {
            Text = "Трассировка лучей";
            Width = 950; Height = 560;
            pictureBox = new PictureBox { Location = new Point(10, 10), Size = new Size(width, height), BorderStyle = BorderStyle.Fixed3D };
            Controls.Add(pictureBox);

            int cx = 670;
            int y = 10;
            Controls.Add(new Label { Text = "Сфера X,Y,Z:", Location = new Point(cx, y), AutoSize = true }); y += 20;
            nudSphereX = new NumericUpDown { Location = new Point(cx, y), Width = 60, DecimalPlaces = 2, Minimum = -50, Maximum = 50, Value = 0 }; nudSphereX.ValueChanged += ParamsChanged; Controls.Add(nudSphereX);
            nudSphereY = new NumericUpDown { Location = new Point(cx + 70, y), Width = 60, DecimalPlaces = 2, Minimum = -50, Maximum = 50, Value = 0 }; nudSphereY.ValueChanged += ParamsChanged; Controls.Add(nudSphereY);
            nudSphereZ = new NumericUpDown { Location = new Point(cx + 140, y), Width = 60, DecimalPlaces = 2, Minimum = -200, Maximum = 200, Value = 3 }; nudSphereZ.ValueChanged += ParamsChanged; Controls.Add(nudSphereZ);
            y += 30;

            Controls.Add(new Label { Text = "Радиус:", Location = new Point(cx, y), AutoSize = true }); y += 20;
            nudRadius = new NumericUpDown { Location = new Point(cx, y), Width = 80, DecimalPlaces = 2, Minimum = 0.1M, Maximum = 50, Value = 1.0M }; nudRadius.ValueChanged += ParamsChanged; Controls.Add(nudRadius);
            y += 40;

            Controls.Add(new Label { Text = "Цвет сферы:", Location = new Point(cx, y), AutoSize = true }); y += 20;
            cbColor = new ComboBox { Location = new Point(cx, y), Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
            cbColor.Items.AddRange(new object[] { "Red", "Green", "Blue", "Yellow", "Magenta", "Cyan" });
            cbColor.SelectedIndex = 0; cbColor.SelectedIndexChanged += ParamsChanged; Controls.Add(cbColor);
            y += 40;

            Controls.Add(new Label { Text = "Источник света X,Y,Z:", Location = new Point(cx, y), AutoSize = true }); y += 20;
            nudLightX = new NumericUpDown { Location = new Point(cx, y), Width = 60, DecimalPlaces = 2, Minimum = -100, Maximum = 100, Value = 5 }; nudLightX.ValueChanged += ParamsChanged; Controls.Add(nudLightX);
            nudLightY = new NumericUpDown { Location = new Point(cx + 70, y), Width = 60, DecimalPlaces = 2, Minimum = -100, Maximum = 100, Value = 5 }; nudLightY.ValueChanged += ParamsChanged; Controls.Add(nudLightY);
            nudLightZ = new NumericUpDown { Location = new Point(cx + 140, y), Width = 60, DecimalPlaces = 2, Minimum = -200, Maximum = 200, Value = -2 }; nudLightZ.ValueChanged += ParamsChanged; Controls.Add(nudLightZ);
            y += 40;

            btnRender = new Button { Text = "Рендер", Location = new Point(cx, y), Width = 120 }; btnRender.Click += ButtonRender_Click; Controls.Add(btnRender);
            btnSave = new Button { Text = "Сохранить в PNG", Location = new Point(cx + 140, y), Width = 110 }; btnSave.Click += ButtonSave_Click; Controls.Add(btnSave);
            y += 40;

            lblStatus = new Label { Text = "Готов.", Location = new Point(cx, y), AutoSize = true };
            Controls.Add(lblStatus);

            sphere = new Sphere(new Vector(0, 0, 3), 1.0, Color.Red);
            light = new Light(new Vector(5, 5, -2), 1.0);
            camera = new Camera(new Vector(0, 0, -1), new Vector(0, 0, 0), new Vector(0, 1, 0), 60.0);

            nudSphereX.Value = (decimal)sphere.Center.X;
            nudSphereY.Value = (decimal)sphere.Center.Y;
            nudSphereZ.Value = (decimal)sphere.Center.Z;
            nudRadius.Value = (decimal)sphere.Radius;
            nudLightX.Value = (decimal)light.Position.X;
            nudLightY.Value = (decimal)light.Position.Y;
            nudLightZ.Value = (decimal)light.Position.Z;
            cbColor.SelectedIndex = 0;
        }

        private void ParamsChanged(object sender, EventArgs e)
        {
            sphere.Center = new Vector((double)nudSphereX.Value, (double)nudSphereY.Value, (double)nudSphereZ.Value);
            sphere.Radius = (double)nudRadius.Value;
            light.Position = new Vector((double)nudLightX.Value, (double)nudLightY.Value, (double)nudLightZ.Value);
            sphere.Color = GetColorFromCombo();
        }

        private Color GetColorFromCombo()
        {
            switch (cbColor.SelectedItem?.ToString())
            {
                case "Green": return Color.Green;
                case "Blue": return Color.Blue;
                case "Yellow": return Color.Yellow;
                case "Magenta": return Color.Magenta;
                case "Cyan": return Color.Cyan;
                default: return Color.Red;
            }
        }

        private void ButtonRender_Click(object sender, EventArgs e)
        {
            btnRender.Enabled = false;
            lblStatus.Text = "Рендеринг...";
            Application.DoEvents();

            Bitmap bmp = new Bitmap(width, height);
            double aspect = (double)width / height;
            double fov = camera.Fov * Math.PI / 180.0;
            double scale = Math.Tan(fov * 0.5);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    double px = (2 * (x + 0.5) / (double)width - 1) * aspect * scale;
                    double py = (1 - 2 * (y + 0.5) / (double)height) * scale;

                    Vector dir = (camera.Forward + camera.Right * px + camera.Up * py).Normalize();
                    Ray ray = new Ray(camera.Position, dir);

                    Color col = TraceRay(ray, sphere, light, 0);

                    bmp.SetPixel(x, y, col);
                }
            }

            pictureBox.Image = bmp;
            lblStatus.Text = "ура, работает";
            btnRender.Enabled = true;
        }


        private Color TraceRay(Ray ray, Sphere sphere, Light light, int depth)
        {
            const double INF = 1e9;
            double nearestT = INF;
            Sphere hitObj = null;
            if (sphere.Intersect(ray, out double t))
            {
                if (t < nearestT)
                {
                    nearestT = t;
                    hitObj = sphere;
                }
            }

            if (hitObj == null)
                return Color.FromArgb(50, 100, 200);

            Vector hitPoint = ray.Origin + ray.Direction * nearestT;
            Vector normal = (hitPoint - hitObj.Center).Normalize();

            double ambient = 0.12;
            Vector lightDir = (light.Position - hitPoint); 
            double distToLight = lightDir.Length();
            lightDir = lightDir.Normalize();

            Ray shadowRay = new Ray(hitPoint + normal * 1e-6, lightDir);
            bool inShadow = false;
            if (sphere.Intersect(shadowRay, out double tSh)) 
            {
                if (tSh < distToLight - 1e-6)
                    inShadow = true;
            }

            double diff = 0.0;
            if (!inShadow)
                diff = Math.Max(0.0, normal.Dot(lightDir)) * light.Intensity;

            double intensity = ambient + diff;
            intensity = Math.Max(0.0, Math.Min(1.0, intensity));

            Color baseCol = hitObj.Color;
            int r = (int)(baseCol.R * intensity);
            int g = (int)(baseCol.G * intensity);
            int b = (int)(baseCol.B * intensity);

            return Color.FromArgb(Math.Max(0, Math.Min(255, r)), Math.Max(0, Math.Min(255, g)), Math.Max(0, Math.Min(255, b)));
        }

        private void ButtonSave_Click(object sender, EventArgs e)
        {
            if (pictureBox.Image == null) 
            { 
                MessageBox.Show("Сначала сгенерировать надо эм"); 
                return; 
            }
            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "PNG Image|*.png", FileName = "render.png" })
            {
                pictureBox.Image.Save(sfd.FileName, System.Drawing.Imaging.ImageFormat.Png);
                MessageBox.Show("Сохранено: " + sfd.FileName);
            }
        }
    }

    static class Program
    {
        static void Main()
        {
            Application.Run(new MainForm());
        }
    }
}