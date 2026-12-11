using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace BTCTicker
{
    /// <summary>
    /// Draws Bit inside the ticker window. Motion is only a 1-bit "frame":
    /// Up and Near hop, Alert shakes - the same picture is nudged a couple of
    /// pixels, so no extra artwork is needed. If drawing ever fails it is
    /// logged once and the box stays blank.
    /// </summary>
    sealed class MascotBox : Control
    {
        Bitmap face;
        bool broken;
        int frame;

        public Mood Mood { get; set; }

        public int Frame
        {
            get { return frame; }
            set { if (frame != value) { frame = value; Invalidate(); } }
        }

        public MascotBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            TabStop = false;
        }

        public void SetFace(Bitmap picture)
        {
            face = picture;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            try
            {
                e.Graphics.Clear(BackColor);
                if (face == null || broken) return;

                int side = Math.Min(Width, Height);
                int unit = Math.Max(1, side / 28); // about 2 px at 100% scale
                int dx = 0, dy = 0;
                if (Mood == Mood.Alert) dx = frame == 1 ? unit : -unit;
                else if (frame == 1) dy = -unit;

                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                e.Graphics.DrawImage(face, new Rectangle(
                    (Width - side) / 2 + dx, (Height - side) / 2 + dy, side, side));
            }
            catch (Exception ex)
            {
                broken = true;
                Log.Error("Mascot paint", ex);
            }
        }
    }
}
