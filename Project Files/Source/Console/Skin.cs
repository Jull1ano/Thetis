//=================================================================
// Skin.cs
//=================================================================
// Provides a way to easily save and restore appearance of common
// .NET controls to xml.
// Copyright (C) 2009  FlexRadio Systems
//
// This program is free software; you can redistribute it and/or
// modify it under the terms of the GNU General Public License
// as published by the Free Software Foundation; either version 2
// of the License, or (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program; if not, write to the Free Software
// Foundation, Inc., 59 Temple Place - Suite 330, Boston, MA  02111-1307, USA.
//
// You may contact us via email at: sales@flex-radio.com.
// Paper mail may be sent to: 
//    FlexRadio Systems
//    8900 Marybank Dr.
//    Austin, TX 78750
//    USA
//
//=================================================================
// Modifications Copyright (C) 2019-2026 Richard Samphire (MW0LGE)
//=================================================================
//
//============================================================================================//
// Dual-Licensing Statement (Applies Only to Author's Contributions, Richard Samphire MW0LGE) //
// ------------------------------------------------------------------------------------------ //
// For any code originally written by Richard Samphire MW0LGE, or for any modifications       //
// made by him, the copyright holder for those portions (Richard Samphire) reserves the       //
// right to use, license, and distribute such code under different terms, including           //
// closed-source and proprietary licences, in addition to the GNU General Public License      //
// granted above. Nothing in this statement restricts any rights granted to recipients under  //
// the GNU GPL. Code contributed by others (not Richard Samphire) remains licensed under      //
// its original terms and is not affected by this dual-licensing statement in any way.        //
// Richard Samphire can be reached by email at :  mw0lge@grange-lane.co.uk                    //
//============================================================================================//

using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Xml;
using System.Security.Cryptography;
using System.Drawing.Imaging;
using System.Collections.Generic;

namespace Thetis
{
    /// <summary>
    /// Designed to allow easy saving/restoring of common .NET controls to xml.
    /// </summary>
    public class Skin
    {
        #region Private Variables

        private enum ImageState
        {
            NormalUp,
            NormalDown,
            DisabledUp,
            DisabledDown,
            FocusedUp,
            FocusedDown,
            MouseOverUp,
            MouseOverDown,
        }

        private static string name;
        private static string path;
        private const string pic_file_ext = ".png";

        private static Console m_objConsole;

        private static string app_data_path = "";
        public static string AppDataPath
        {
            set { app_data_path = value; }
        }

        #endregion

        #region Main
        public static void SetConsole(Console objConsole)
        {
            m_objConsole = objConsole;
        }

        /// <summary>
        /// Saves a forms appearance including properties of the form and its controls to xml.
        /// </summary>
        /// <param name="name">name of file to be saved</param>
        /// <param name="path">path to save file</param>
        /// <param name="f">Form to save</param>
        public static void Save(string name, string p, Form f)
        {
            Skin.path = p + "\\" + name;
            Skin.name = name;
            XmlTextWriter writer = new XmlTextWriter(path + "\\" + name + ".xml", Encoding.UTF8);
            writer.Formatting = Formatting.Indented;
            writer.WriteStartDocument();
            writer.WriteStartElement("Form");

            SaveForm(f, writer);
            
            writer.WriteStartElement("Controls");

            foreach (Control c in f.Controls)
                Save(c, writer);

            writer.WriteEndElement();
            writer.WriteEndElement();
            writer.WriteEndDocument();
            writer.Close();    
        }

        /// <summary>
        /// Restores a forms appearance including properties of the form and its controls from xml.
        /// </summary>
        /// <param name="name">name of file to be used</param>
        /// <param name="path">path to file</param>
        /// <param name="f">Form to restore</param>
        /// <returns></returns>
        public static bool Restore(string name, string p, Form f)
        {
            path = p + "\\" + name;
            forkListSkin(f.Name); // Jull1ano fork: the skin folder listed once, its pictures decoded on all cores
            Skin.name = name;

            if (skinFileExists(path + "\\" + f.Name + "\\" + f.Name + pic_file_ext))
            {
                if (!(f is Console))
                {
                    f.BackgroundImage = loadImage(path + "\\" + f.Name + "\\" + f.Name + pic_file_ext);
                }
                else
                {
                    m_objConsole.CachedBackgroundImage = loadImage(path + "\\" + f.Name + "\\" + f.Name + pic_file_ext);
                }
            }
            else if (skinFileExists(path + "\\" + "Console" + "\\" + "Console" + pic_file_ext))
            {
                if (!(f is Console))
                {
                    f.BackgroundImage = loadImage(path + "\\" + "Console" + "\\" + "Console" + pic_file_ext);
                }
                else
                {
                    m_objConsole.CachedBackgroundImage = loadImage(path + "\\" + "Console" + "\\" + "Console" + pic_file_ext);
                }
            }
            else
            {
                if (!(f is Console))
                {
                    f.BackgroundImage = null;
                }
                else
                {
                    m_objConsole.CachedBackgroundImage = null;
                }
            }

            foreach (Control c in f.Controls) // load in images
                ReadImages(c);

            if (!skinFileExists(path + "\\" + name + ".xml"))
            {
                /*TextWriter writer = new StreamWriter(app_data_path + "\\xml_error.log", true);
               writer.WriteLine(DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToShortTimeString() + " " +
                   "File not found ("+path + ".xml.\n");
               writer.Close();
               MessageBox.Show("Error reading skin.  File not found.",
                   "Skin file error",
                   MessageBoxButtons.OK,
                   MessageBoxIcon.Error);*/
                ForkTheme.Load(null); // Jull1ano fork: no xml, none of the fork's theme extras
                ForkTheme.Apply(f);
                return true;
            }

            XmlDocument doc = new XmlDocument();
            try
            {
                doc.Load(path + "\\" + name + ".xml");
            }
            catch (Exception ex)
            {
                TextWriter writer = new StreamWriter(app_data_path + "\\xml_error.log", true);
                writer.WriteLine(DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToShortTimeString() + " " +
                    ex.Message + "\n\n" + ex.StackTrace + "\n");
                writer.Close();
                MessageBox.Show("Error reading Skin file.\n\n" + ex.Message + "\n\n" + ex.StackTrace,
                    "Skin file error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return false;
            }

            XmlNodeList matches = doc.GetElementsByTagName("Form");

            RestoreForm(f, doc);

            foreach (Control c in f.Controls)
                Restore(c, doc);

            ForkTheme.Load(doc); // Jull1ano fork: the skin's extras (ForkTheme.cs)
            ForkTheme.Apply(f);

            return true;
        }

        private static void Save(Control c, XmlTextWriter writer)
        {
            Control temp = c as Button;
            if (temp != null)
            {
                SaveButton((Button)c, writer);
                return;
            }

            temp = c as CheckBox;
            if (temp != null)
            {
                SaveCheckBox((CheckBox)c, writer);
                return;
            }

            temp = c as ComboBox;
            if (temp != null)
            {
                SaveComboBox((ComboBox)c, writer);
                return;
            }

            temp = c as Label;
            if (temp != null)
            {
                SaveLabel((Label)c, writer);
                return;
            }

            temp = c as NumericUpDown;
            if (temp != null)
            {
                SaveNumericUpDown((NumericUpDown)c, writer);
                return;
            }

            temp = c as PrettyTrackBar;
            if (temp != null)
            {
                SavePrettyTrackBar((PrettyTrackBar)c, writer);
                return;
            }

            temp = c as PictureBox;
            if (temp != null)
            {
                SavePictureBox((PictureBox)c, writer);
                return;
            }

            temp = c as RadioButton;
            if (temp != null)
            {
                SaveRadioButton((RadioButton)c, writer);
                return;
            }

            temp = c as TextBox;
            if (temp != null)
            {
                SaveTextBox((TextBox)c, writer);
                return;
            }

            temp = c as GroupBox;
            if (temp != null)
            {
                GroupBox grp = (GroupBox)c;
                writer.WriteStartElement(c.Name);
                SaveGroupBox(grp, writer);
                writer.WriteStartElement("Controls");
                foreach (Control c2 in grp.Controls)
                    Save(c2, writer);
                writer.WriteEndElement(); // controls
                writer.WriteEndElement(); // groupbox
                return;
            }

            temp = c as Panel;
            if (temp != null)
            {
                Panel pnl = (Panel)c;
                writer.WriteStartElement(c.Name);
                SavePanel(pnl, writer);
                writer.WriteStartElement("Controls");
                foreach (Control c2 in pnl.Controls)
                    Save(c2, writer);
                writer.WriteEndElement(); // controls
                writer.WriteEndElement(); // panel
                return;
            }
        }

        private static void Restore(Control c, XmlDocument doc)
        {
            Control temp;

            temp = c as GroupBox;
            if (temp != null)
            {
                GroupBox grp = (GroupBox)c;
                RestoreGroupBox(grp, doc);
                foreach (Control c2 in grp.Controls)
                    Restore(c2, doc);
                return;
            }

            temp = c as Panel;
            if (temp != null)
            {
                Panel pnl = (Panel)c;
                RestorePanel(pnl, doc);
                foreach (Control c2 in pnl.Controls)
                    Restore(c2, doc);
                return;
            }

            temp = c as Button;
            if (temp != null)
            {
                RestoreButton((Button)c, doc);
                return;
            }

            temp = c as CheckBox;
            if (temp != null)
            {
                RestoreCheckBox((CheckBox)c, doc);
                return;
            }

            temp = c as ComboBox;
            if (temp != null)
            {
                RestoreComboBox((ComboBox)c, doc);
                return;
            }

            temp = c as Label;
            if (temp != null)
            {
                RestoreLabel((Label)c, doc);
                return;
            }

            temp = c as NumericUpDown;
            if (temp != null)
            {
                RestoreNumericUpDown((NumericUpDown)c, doc);
                return;
            }

            temp = c as PrettyTrackBar;
            if (temp != null)
            {
                RestorePrettyTrackBar((PrettyTrackBar)c, doc);
                return;
            }

            temp = c as PictureBox;
            if (temp != null)
            {
                RestorePictureBox((PictureBox)c, doc);
                return;
            }

            temp = c as RadioButton;
            if (temp != null)
            {
                RestoreRadioButton((RadioButton)c, doc);
                return;
            }

            temp = c as TextBox;
            if (temp != null)
            {
                RestoreTextBox((TextBox)c, doc);
                return;
            }
        }

        private static void ReadImages(Control c)
        {
            Control temp = c as GroupBox;
            if (temp != null)
            {
                GroupBox grp = (GroupBox)c;
                SetBackgroundImage(c);
                foreach (Control c2 in grp.Controls)
                    ReadImages(c2);
                return;
            }

            temp = c as Panel;
            if (temp != null)
            {
                Panel pnl = (Panel)c;
                SetBackgroundImage(c);
                foreach (Control c2 in pnl.Controls)
                    ReadImages(c2);
                return;
            }

            temp = c as Button;
            if (temp != null)
            {
                SetupButtonImages((Button)c);
                return;
            }

            temp = c as CheckBox;
            if (temp != null)
            {
                if(((CheckBox)c).Appearance == Appearance.Button)
                    SetupCheckBoxImages((CheckBox)c);
                return;
            }

            temp = c as Label;
            if (temp != null)
            {
                SetBackgroundImage(c);
                return;
            }

            temp = c as PrettyTrackBar;
            if (temp != null)
            {
                SetupPrettyTrackBarImages((PrettyTrackBar)c);
                return;
            }

            temp = c as PictureBox;
            if (temp != null)
            {
                SetBackgroundImage((PictureBox)c);
                return;
            }

            temp = c as RadioButton;
            if (temp != null)
            {
                if (((RadioButton)c).Appearance == Appearance.Button)
                    SetupRadioButtonImages((RadioButton)c);
                return;
            }

            temp = c as ucQuickRecall;
            if (temp != null)
            {
                SetupQuickRecallImages((ucQuickRecall)c);
                return;
            }

            temp = c as ucInfoBar;
            if (temp != null)
            {
                SetupInfoBar((ucInfoBar)c);
                return;
            }
        }

        #endregion

        #region Control Specific

        #region Form

        private static void SaveForm(Form ctrl, XmlTextWriter writer)
        {
            writer.WriteElementString("Name", ctrl.Name);            
            writer.WriteElementString("BackColor", ctrl.BackColor.Name);
            writer.WriteElementString("BackgroundImageLayout", ctrl.BackgroundImageLayout.ToString());
            SaveFont(ctrl.Font, writer);
            writer.WriteElementString("ForeColor", ctrl.ForeColor.Name);           
            SaveSize(ctrl.Size, writer);
            writer.WriteElementString("Text", ctrl.Text);
            writer.WriteElementString("TransparencyKey", ctrl.TransparencyKey.Name);
        }

        private static void RestoreForm(Form ctrl, XmlDocument doc)
        {
            XmlNodeList matches = doc.GetElementsByTagName("Form");
            if (matches.Count == 0) // not found
                return;

            Debug.Assert(matches.Count == 1);

            foreach (XmlNode node in matches[0].ChildNodes)
            {
                switch (node.LocalName)
                {
                    case "BackColor":
                        ctrl.BackColor = StringToColor(node.InnerText);
                        break;
                    case "BackgroundImageLayout":
                        ctrl.BackgroundImageLayout = (ImageLayout)Enum.Parse(typeof(ImageLayout), node.InnerText);
                        break;
                    case "Font":
                        ctrl.Font = RestoreFont(node);
                        break;
                    case "ForeColor":
                        ctrl.ForeColor = StringToColor(node.InnerText);
                        break;
                    case "Size":
                        ctrl.Size = RestoreSize(node);
                        break;
                    case "Text":
                        ctrl.Text = node.InnerText;
                        break;
                    /*case "TransparencyKey":
                        ctrl.TransparencyKey = StringToColor(node.InnerText);
                        break;*/
                }
            }
        }

        #endregion

        #region GroupBox

        private static void SaveGroupBox(GroupBox ctrl, XmlTextWriter writer)
        {
            writer.WriteElementString("Type", "GroupBox");
            writer.WriteElementString("BackColor", ctrl.BackColor.Name);
            writer.WriteElementString("BackGroundImageLayout", ctrl.BackgroundImageLayout.ToString());
            SaveFont(ctrl.Font, writer);
            writer.WriteElementString("ForeColor", ctrl.ForeColor.Name);
            SaveLocation(ctrl.Location, writer);
            SaveSize(ctrl.Size, writer);
            writer.WriteElementString("Text", ctrl.Text);
        }

        private static void RestoreGroupBox(GroupBox ctrl, XmlDocument doc)
        {
            XmlNodeList matches = doc.GetElementsByTagName(ctrl.Name);
            if (matches.Count == 0) // not found
                return;

            Debug.Assert(matches.Count == 1);

            foreach (XmlNode node in matches[0].ChildNodes)
            {
                switch (node.LocalName)
                {
                    case "BackColor":
                        ctrl.BackColor = StringToColor(node.InnerText);
                        break;
                    case "BackgroundImageLayout":
                        ctrl.BackgroundImageLayout = (ImageLayout)Enum.Parse(typeof(ImageLayout), node.InnerText);
                        break;
                    case "Font":
                        ctrl.Font = RestoreFont(node);
                        break;
                    case "ForeColor":
                        ctrl.ForeColor = StringToColor(node.InnerText);
                        break;
                    case "Location":
                        ctrl.Location = RestoreLocation(node);
                        break;
                    case "Size":
                        ctrl.Size = RestoreSize(node);
                        break;
                    case "Text":
                        ctrl.Text = node.InnerText;
                        break;
                }
            }
        }

        #endregion

        #region Panel

        private static void SavePanel(Panel ctrl, XmlTextWriter writer)
        {            
            writer.WriteElementString("Type", "Panel");
            writer.WriteElementString("BackColor", ctrl.BackColor.Name);
            writer.WriteElementString("BackGroundImageLayout", ctrl.BackgroundImageLayout.ToString());
            writer.WriteElementString("BorderStyle", ctrl.BorderStyle.ToString());
            SaveLocation(ctrl.Location, writer);
            SaveSize(ctrl.Size, writer);
        }

        private static void RestorePanel(Panel ctrl, XmlDocument doc)
        {
            XmlNodeList matches = doc.GetElementsByTagName(ctrl.Name);
            if (matches.Count == 0) // not found
                return;

            Debug.Assert(matches.Count == 1);

            foreach (XmlNode node in matches[0].ChildNodes)
            {
                switch (node.LocalName)
                {
                    case "BackColor":
                        ctrl.BackColor = StringToColor(node.InnerText);
                        break;
                    case "BackgroundImageLayout":
                        ctrl.BackgroundImageLayout = (ImageLayout)Enum.Parse(typeof(ImageLayout), node.InnerText);
                        break;
                    case "Location":
                        ctrl.Location = RestoreLocation(node);
                        break;
                    case "Size":
                        ctrl.Size = RestoreSize(node);
                        break;
                    case "Text":
                        ctrl.Text = node.InnerText;
                        break;
                }
            }
        }

        #endregion

        #region Button

        private static void SaveButton(Button ctrl, XmlTextWriter writer)
        {
            writer.WriteStartElement(ctrl.Name);
            writer.WriteElementString("Type", "Button");
            writer.WriteElementString("BackColor", ctrl.BackColor.Name);
            writer.WriteElementString("BackGroundImageLayout", ctrl.BackgroundImageLayout.ToString());
            SaveFlatAppearance(ctrl.FlatAppearance, writer);
            writer.WriteElementString("FlatStyle", ctrl.FlatStyle.ToString());            
            SaveFont(ctrl.Font, writer);
            writer.WriteElementString("ForeColor", ctrl.ForeColor.Name);
            SaveLocation(ctrl.Location, writer);
            SaveSize(ctrl.Size, writer);
            writer.WriteElementString("Text", ctrl.Text);
            writer.WriteElementString("UseVisualStyleBackColor", ctrl.UseVisualStyleBackColor.ToString());
            writer.WriteEndElement();
        }

        private static void RestoreButton(Button ctrl, XmlDocument doc)
        {
            XmlNodeList matches = doc.GetElementsByTagName(ctrl.Name);
            if (matches.Count == 0) // not found
                return;

            Debug.Assert(matches.Count == 1);

            foreach (XmlNode node in matches[0].ChildNodes)
            {
                switch (node.LocalName)
                {
                    case "BackColor":
                        ctrl.BackColor = StringToColor(node.InnerText);
                        break;
                    case "BackgroundImageLayout":
                        ctrl.BackgroundImageLayout = (ImageLayout)Enum.Parse(typeof(ImageLayout), node.InnerText);
                        break;
                    case "FlatAppearance":
                        foreach(XmlNode x in node.ChildNodes)
                        {
                            switch (x.LocalName)
                            {
                                case "BorderColor":
                                    ctrl.FlatAppearance.BorderColor = StringToColor(x.InnerText);
                                    break;
                                case "BorderSize":
                                    ctrl.FlatAppearance.BorderSize = int.Parse(x.InnerText);
                                    break;
                            }
                        }
                        break;
                    case "FlatStyle":
                        ctrl.FlatStyle = (FlatStyle)Enum.Parse(typeof(FlatStyle), node.InnerText);
                        break;
                    case "Font":
                        ctrl.Font = RestoreFont(node);
                        break;
                    case "ForeColor":
                        ctrl.ForeColor = StringToColor(node.InnerText);
                        break;
                    case "Location":
                        ctrl.Location = RestoreLocation(node);
                        break;
                    case "Size":
                        ctrl.Size = RestoreSize(node);
                        break;
                    case "Text":
                        ctrl.Text = node.InnerText;
                        break;
                    case "UseVisualStyleBackColor":
                        ctrl.UseVisualStyleBackColor = bool.Parse(node.InnerText);
                        break;
                }
            }
        }
        private static void SetupQuickRecallImages(ucQuickRecall ctrl)
        {
            for (int ii = 0; ii < 3; ii++)
            {
                Button b;
                string sBut;
                switch (ii)
                {
                    case 0:
                        sBut = "_previous";
                        b = ctrl.PreviousButton;
                        break;
                    case 1:
                        sBut = "_list";
                        b = ctrl.ListButton;
                        break;
                    case 2:
                        sBut = "_next";
                        b = ctrl.NextButton;
                        break;
                    default:
                        sBut = "_previous";
                        b = ctrl.PreviousButton;
                        break;
                }

                if (b.ImageList == null)
                    b.ImageList = new ImageList();
                else b.ImageList.Images.Clear();
                b.ImageList.ImageSize = b.Size; // may be an issue with smaller images
                b.ImageList.ColorDepth = ColorDepth.Depth32Bit;
                HighDpi.ArrowGeom tri = null; // Jull1ano fork: the arrow's shape, from this button's first picture

                for (int i = 0; i < 8; i++)
                {
                    if (skinFileExists(path + "\\" + ctrl.TopLevelControl.Name + "\\" + ctrl.Name + sBut + "-" + i.ToString() + pic_file_ext))
                    {
                        Image img = loadImage(path + "\\" + ctrl.TopLevelControl.Name + "\\" + ctrl.Name + sBut + "-" + i.ToString() + pic_file_ext);
                        if(img != null) b.ImageList.Images.Add(((ImageState)i).ToString(), forkCrispArrow(img, b, ii, ref tri));
                    }
                    else
                    {
                        if (skinFileExists(path + "\\" + "Console" + "\\" + ctrl.Name + sBut + "-" + i.ToString() + pic_file_ext))
                        {
                            Image img = loadImage(path + "\\" + "Console" + "\\" + ctrl.Name + sBut + "-" + i.ToString() + pic_file_ext);
                            if(img != null) b.ImageList.Images.Add(((ImageState)i).ToString(), forkCrispArrow(img, b, ii, ref tri));
                        }
                    }
                }

                if (b.ImageList.Images.Count > 0) b.Text = ""; // clear the text if using an image //MW0LGE_21f
                setupButtonHandlers(b);
                Button_StateChanged(b, EventArgs.Empty);
            }
        }
        // Jull1ano fork: at high DPI the QuickRecall arrows (20 px skin pictures, stretched and blurry at 200 %) are
        // redrawn sharp at the button's size: the face's outline and the triangle drawn one screen pixel sharp
        // (HighDpi.CrispArrowImage). The shape is measured once per button from its first picture, so it stays put
        // when the button changes state. which: 0 previous (left), 1 list (down), 2 next (right).
        private static Image forkCrispArrow(Image img, Button b, int which, ref HighDpi.ArrowGeom tri)
        {
            if (!HighDpi.Enabled || img == null || b.Width <= 0 || b.Height <= 0) return img;
            if (img.Width == b.Width && img.Height == b.Height) return img;
            int dir = which == 0 ? 0 : (which == 1 ? 1 : 2);
            if (tri == null) tri = HighDpi.ArrowShape(img, dir);
            if (tri == null) return img;
            Image crisp = HighDpi.CrispArrowImage(img, b.Width, b.Height, tri);
            if (crisp != null) ForkHover.SetShape(b, HighDpi.ArrowFacePath(tri, b.Width, b.Height)); // the hover inside the face only
            return crisp ?? img;
        }
        private static void setupButtonHandlers(Button ctrl)
        {
            EventHandler handler = new EventHandler(Button_StateChanged);
            ctrl.Click -= handler; // remove handlers first to ensure they don't get added multiple times
            ctrl.Click += handler;
            ctrl.EnabledChanged -= handler;
            ctrl.EnabledChanged += handler;
            ctrl.MouseEnter -= new EventHandler(Button_MouseEnter);
            ctrl.MouseEnter += new EventHandler(Button_MouseEnter);
            ctrl.MouseLeave -= handler;
            ctrl.MouseLeave += handler;
            ctrl.MouseDown -= new MouseEventHandler(Button_MouseDown);
            ctrl.MouseDown += new MouseEventHandler(Button_MouseDown);
            ctrl.MouseUp -= new MouseEventHandler(Button_MouseUp);
            ctrl.MouseUp += new MouseEventHandler(Button_MouseUp);
            ctrl.GotFocus -= handler;
            ctrl.GotFocus += handler;
            ctrl.LostFocus -= handler;
            ctrl.LostFocus += handler;

            ctrl.BackgroundImage = null;
        }
        private static Dictionary<string, ImageList> _shared_image_lists = new Dictionary<string, ImageList>();
        private static void SetupButtonImages(Button ctrl)
        {
            string skey = "";
            for (int i = 0; i < 8; i++)
            {
                string spath = path + "\\" + ctrl.TopLevelControl.Name + "\\" + ctrl.Name + "-" + i.ToString() + pic_file_ext;
                if(!skinFileExists(spath))
                    spath = path + "\\" + "Console" + "\\" + ctrl.Name + "-" + i.ToString() + pic_file_ext;
                if (skinFileExists(spath))
                {
                    Image img = loadImage(spath); // load to cache it                
                    if (_image_cache_map.ContainsKey(spath))
                    {
                        skey += _image_cache_map[spath];
                    }
                }
            }
            if (!string.IsNullOrEmpty(skey))
            {
                skey += "_" + ctrl.Size.Width.ToString() + "_" + ctrl.Size.Height.ToString();
                if (!_shared_image_lists.ContainsKey(skey))
                {
                    _shared_image_lists.Add(skey, new ImageList());
                    _shared_image_lists[skey].ImageSize = ctrl.Size;
                    _shared_image_lists[skey].ColorDepth = ColorDepth.Depth32Bit;
                }
                ctrl.ImageList = _shared_image_lists[skey];

                for (int i = 0; i < 8; i++)
                {
                    string sstate = ((ImageState)i).ToString();
                    string spath = path + "\\" + ctrl.TopLevelControl.Name + "\\" + ctrl.Name + "-" + i.ToString() + pic_file_ext;
                    Image img = getImageFromFilePath(spath);
                    if (img == null)
                    {
                        spath = path + "\\" + "Console" + "\\" + ctrl.Name + "-" + i.ToString() + pic_file_ext;
                        img = getImageFromFilePath(spath);
                    }

                    if (img != null && !_shared_image_lists[skey].Images.ContainsKey(sstate))
                    {
                        img = resizeImage(img, ctrl);
                        _shared_image_lists[skey].Images.Add(sstate, img);
                    }
                }
            }
            if(ctrl.ImageList == null) ctrl.ImageList = new ImageList(); // just assign one, it wont be used as no images were found

            //EventHandler handler = new EventHandler(Button_StateChanged);
            //ctrl.Click -= handler; // remove handlers first to ensure they don't get added multiple times
            //ctrl.Click += handler;
            //ctrl.EnabledChanged -= handler;
            //ctrl.EnabledChanged += handler;
            //ctrl.MouseEnter -= new EventHandler(Button_MouseEnter);
            //ctrl.MouseEnter += new EventHandler(Button_MouseEnter);
            //ctrl.MouseLeave -= handler;
            //ctrl.MouseLeave += handler;
            //ctrl.MouseDown -= new MouseEventHandler(Button_MouseDown);
            //ctrl.MouseDown += new MouseEventHandler(Button_MouseDown);
            //ctrl.MouseUp -= new MouseEventHandler(Button_MouseUp);
            //ctrl.MouseUp += new MouseEventHandler(Button_MouseUp);
            //ctrl.GotFocus -= handler;
            //ctrl.GotFocus += handler;
            //ctrl.LostFocus -= handler;
            //ctrl.LostFocus += handler;

            //ctrl.BackgroundImage = null;
            setupButtonHandlers(ctrl);
            Button_StateChanged(ctrl, EventArgs.Empty);
        }

        private static void Button_StateChanged(object sender, EventArgs e)
        {
            Button ctrl = (Button)sender;
            ImageState state = ImageState.NormalUp;

            if (!ctrl.Enabled &&
                ctrl.ImageList.Images.IndexOfKey(ImageState.DisabledUp.ToString()) >= 0)
            {
                state = ImageState.DisabledUp;
            }
            else if (ctrl.Focused &&
                ctrl.ImageList.Images.IndexOfKey(ImageState.FocusedUp.ToString()) >= 0)
            {
                state = ImageState.FocusedUp;
            }
            else
            {
                state = ImageState.NormalUp;
            }

            SetButtonImageState(ctrl, state);
        }

        private static void Button_MouseEnter(object sender, EventArgs e)
        {
            Button ctrl = (Button)sender;
            if (!ctrl.Enabled) return;

            ImageState state = ImageState.MouseOverUp;

            SetButtonImageState(ctrl, state);
        }

        private static void Button_MouseDown(object sender, MouseEventArgs e)
        {
            Button ctrl = (Button)sender;
            if (!ctrl.Enabled) return;

            ImageState state = ImageState.NormalDown;

            SetButtonImageState(ctrl, state);
        }

        private static void Button_MouseUp(object sender, MouseEventArgs e)
        {
            Button_StateChanged(sender, EventArgs.Empty);
        }

        private static void SetButtonImageState(Button ctrl, ImageState state)
        {
            if (ctrl.ImageList == null) return;
            int index = ctrl.ImageList.Images.IndexOfKey(state.ToString());
            if (index < 0) return;
            ctrl.BackgroundImage = ctrl.ImageList.Images[index];
        }

        #endregion

        #region CheckBox

        private static void SaveCheckBox(CheckBox ctrl, XmlTextWriter writer)
        {
            writer.WriteStartElement(ctrl.Name);
            writer.WriteElementString("Type", "CheckBox");
            writer.WriteElementString("Appearance", ctrl.Appearance.ToString());
            writer.WriteElementString("AutoSize", ctrl.AutoSize.ToString());
            writer.WriteElementString("BackColor", ctrl.BackColor.Name);
            writer.WriteElementString("BackGroundImageLayout", ctrl.BackgroundImageLayout.ToString());
            SaveFlatAppearance(ctrl.FlatAppearance, writer);
            writer.WriteElementString("FlatStyle", ctrl.FlatStyle.ToString());
            SaveFont(ctrl.Font, writer);
            writer.WriteElementString("ForeColor", ctrl.ForeColor.Name);
            SaveLocation(ctrl.Location, writer);
            SaveSize(ctrl.Size, writer);
            writer.WriteElementString("Text", ctrl.Text);
            writer.WriteElementString("UseVisualStyleBackColor", ctrl.UseVisualStyleBackColor.ToString());
            writer.WriteEndElement();
        }

        private static void RestoreCheckBox(CheckBox ctrl, XmlDocument doc)
        {
            XmlNodeList matches = doc.GetElementsByTagName(ctrl.Name);
            if (matches.Count == 0) // not found
                return;

            Debug.Assert(matches.Count == 1);

            foreach (XmlNode node in matches[0].ChildNodes)
            {
                switch (node.LocalName)
                {
                    case "Appearance":
                        ctrl.Appearance = (Appearance)Enum.Parse(typeof(Appearance), node.InnerText);
                        break;
                    case "AutoSize":
                        ctrl.AutoSize = bool.Parse(node.InnerText);
                        break;
                    case "BackColor":
                        ctrl.BackColor = StringToColor(node.InnerText);
                        break;
                    case "BackgroundImageLayout":
                        ctrl.BackgroundImageLayout = (ImageLayout)Enum.Parse(typeof(ImageLayout), node.InnerText);
                        break;
                    case "FlatAppearance":
                        foreach (XmlNode x in node.ChildNodes)
                        {
                            switch (x.LocalName)
                            {
                                case "BorderColor":
                                    ctrl.FlatAppearance.BorderColor = StringToColor(x.InnerText);
                                    break;
                                case "BorderSize":
                                    ctrl.FlatAppearance.BorderSize = int.Parse(x.InnerText);
                                    break;
                            }
                        }
                        break;
                    case "FlatStyle":
                        ctrl.FlatStyle = (FlatStyle)Enum.Parse(typeof(FlatStyle), node.InnerText);
                        break;
                    case "Font":
                        ctrl.Font = RestoreFont(node);
                        break;
                    case "ForeColor":
                        ctrl.ForeColor = StringToColor(node.InnerText);
                        break;
                    case "Location":
                        ctrl.Location = RestoreLocation(node);
                        break;
                    case "Size":
                        ctrl.Size = RestoreSize(node);
                        break;
                    case "Text":
                        ctrl.Text = node.InnerText;
                        break;
                    case "UseVisualStyleBackColor":
                        ctrl.UseVisualStyleBackColor = bool.Parse(node.InnerText);
                        break;
                }
            }
        }

        // Jull1ano fork: the SNAP and MARKS buttons (ForkLook.cs) are in no skin: they take the pictures of CTUN beside them
        private static string forkPictures(CheckBox c) { return c.Name == "chkForkSnap" || c.Name == "chkForkMarks" ? "chkFWCATU" : c.Name; }

        private static void SetupCheckBoxImages(CheckBox ctrl)
        {
            string skey = "";
            for (int i=0; i<8; i++)
            {
                string spath = path + "\\" + ctrl.TopLevelControl.Name + "\\" + forkPictures(ctrl) + "-" + i.ToString() + pic_file_ext;
                if (!skinFileExists(spath))
                    spath = path + "\\" + "Console" + "\\" + forkPictures(ctrl) + "-" + i.ToString() + pic_file_ext;
                if (skinFileExists(spath))
                {
                    Image img = loadImage(spath); // load to cache it
                    if (_image_cache_map.ContainsKey(spath))
                    {
                        skey += _image_cache_map[spath];
                    }
                }
            }
            if (!string.IsNullOrEmpty(skey))
            {
                skey += "_" + ctrl.Size.Width.ToString() + "_" + ctrl.Size.Height.ToString();
                if (!_shared_image_lists.ContainsKey(skey))
                {
                    _shared_image_lists.Add(skey, new ImageList());
                    _shared_image_lists[skey].ImageSize = ctrl.Size;
                    _shared_image_lists[skey].ColorDepth = ColorDepth.Depth32Bit;
                }
                ctrl.ImageList = _shared_image_lists[skey];

                for (int i = 0; i < 8; i++)
                {
                    string sstate = ((ImageState)i).ToString();
                    string spath = path + "\\" + ctrl.TopLevelControl.Name + "\\" + forkPictures(ctrl) + "-" + i.ToString() + pic_file_ext;
                    Image img = getImageFromFilePath(spath);
                    if (img == null)
                    {
                        spath = path + "\\" + "Console" + "\\" + forkPictures(ctrl) + "-" + i.ToString() + pic_file_ext;
                        img = getImageFromFilePath(spath);
                    }
                    if (img != null && !_shared_image_lists[skey].Images.ContainsKey(sstate))
                    {
                        img = resizeImage(img, ctrl);
                        _shared_image_lists[skey].Images.Add(sstate, img);
                    }
                }
            }
            if (ctrl.ImageList == null) ctrl.ImageList = new ImageList(); // just assign one, it wont be used as no images were found

            setupCheckBoxHandlers(ctrl);
           
            CheckBox_StateChanged(ctrl, EventArgs.Empty);
        }

        // Jull1ano fork: a check box drawn with another one's skin images (the NR2..NR4 buttons use chkNR's)
        public static void SkinLike(CheckBox from, CheckBox to)
        {
            if (from == null || to == null || from.ImageList == null) return;
            to.ImageList = from.ImageList;
            setupCheckBoxHandlers(to);
            CheckBox_StateChanged(to, EventArgs.Empty);
        }

        private static void setupCheckBoxHandlers(CheckBox ctrl)
        {
            EventHandler handler = new EventHandler(CheckBox_StateChanged);
            ctrl.CheckedChanged -= handler; // remove handlers first to ensure they don't get added multiple times
            ctrl.CheckedChanged += handler;
            ctrl.EnabledChanged -= handler;
            ctrl.EnabledChanged += handler;
            ctrl.MouseEnter -= new EventHandler(CheckBox_MouseEnter);
            ctrl.MouseEnter += new EventHandler(CheckBox_MouseEnter);
            ctrl.MouseLeave -= handler;
            ctrl.MouseLeave += handler;
            ctrl.GotFocus -= handler;
            ctrl.GotFocus += handler;
            ctrl.LostFocus -= handler;
            ctrl.LostFocus += handler;

            ctrl.BackgroundImage = null;
        }
        private static void SetupInfoBar(ucInfoBar ctrl)
        {
            for (int ii = 0; ii < 2; ii++)
            {
                CheckBox b;
                string sBut = "_button" + (ii+1).ToString();

                if (ii == 0)
                    b = ctrl.Button1;
                else
                    b = ctrl.Button2;

                if (b.ImageList == null)
                    b.ImageList = new ImageList();
                else b.ImageList.Images.Clear();

                b.ImageList.ImageSize = b.Size; // may be an issue with smaller images
                b.ImageList.ColorDepth = ColorDepth.Depth32Bit;

                for (int i = 0; i < 8; i++)
                {
                    if (skinFileExists(path + "\\" + ctrl.TopLevelControl.Name + "\\" + ctrl.Name + sBut + "-" + i.ToString() + pic_file_ext))
                    {
                        Image img = loadImage(path + "\\" + ctrl.TopLevelControl.Name + "\\" + ctrl.Name + sBut + "-" + i.ToString() + pic_file_ext);
                        if(img != null) b.ImageList.Images.Add(((ImageState)i).ToString(), img);
                    }
                    else
                    {
                        if (skinFileExists(path + "\\" + "Console" + "\\" + ctrl.Name + sBut + "-" + i.ToString() + pic_file_ext))
                        {
                            Image img = loadImage(path + "\\" + "Console" + "\\" + ctrl.Name + sBut + "-" + i.ToString() + pic_file_ext);
                            if(img != null) b.ImageList.Images.Add(((ImageState)i).ToString(), img);
                        }
                    }
                }

                if (b.ImageList.Images.Count > 0)
                {
                    b.BackColor = Color.Transparent;
                    b.FlatAppearance.CheckedBackColor = Color.Transparent;
                    b.FlatAppearance.MouseOverBackColor = Color.Transparent;
                    b.FlatAppearance.MouseDownBackColor = Color.Transparent;
                }
                else
                {
                    b.BackColor = Color.Transparent;
                    b.FlatAppearance.CheckedBackColor = Color.Silver;
                    b.FlatAppearance.MouseOverBackColor = Color.Gray;
                    b.FlatAppearance.MouseDownBackColor = Color.Gray;
                }

                setupCheckBoxHandlers(b);
                CheckBox_StateChanged(b, EventArgs.Empty);

                //setup the 1-8 buttons
                for(int n = 0; n < 8; n++)
                {
                    CheckBox popupButton = ctrl.GetPopupButton(ii + 1, n);
                    if (popupButton != null)
                    {
                        if (popupButton.ImageList == null)
                            popupButton.ImageList = new ImageList();
                        else popupButton.ImageList.Images.Clear();
                        popupButton.ImageList.ImageSize = popupButton.Size;
                        popupButton.ImageList.ColorDepth = ColorDepth.Depth32Bit;

                        if (b.ImageList.Images.Count > 0)
                        {
                            // copy images !
                            for (int nn = 0;nn < b.ImageList.Images.Count; nn++)
                            {
                                popupButton.ImageList.Images.Add(b.ImageList.Images.Keys[nn], b.ImageList.Images[nn]);
                            }
                            //
                            popupButton.BackColor = Color.Transparent;
                            popupButton.FlatAppearance.CheckedBackColor = Color.Transparent;
                            popupButton.FlatAppearance.MouseOverBackColor = Color.Transparent;
                            popupButton.FlatAppearance.MouseDownBackColor = Color.Transparent;
                        }
                        else
                        {
                            popupButton.BackColor = Color.Transparent;
                            popupButton.FlatAppearance.CheckedBackColor = Color.Silver;
                            popupButton.FlatAppearance.MouseOverBackColor = Color.Gray;
                            popupButton.FlatAppearance.MouseDownBackColor = Color.Gray;
                        }
                        setupCheckBoxHandlers(popupButton);
                        CheckBox_StateChanged(popupButton, EventArgs.Empty);
                    }
                }
            }
        }
        private static void CheckBox_StateChanged(object sender, EventArgs e)
        {
            CheckBox ctrl = (CheckBox)sender;
            ImageState state = ImageState.NormalUp;

            if (!ctrl.Enabled &&
                ctrl.ImageList.Images.IndexOfKey(ImageState.DisabledDown.ToString()) >= 0 &&
                ctrl.ImageList.Images.IndexOfKey(ImageState.DisabledUp.ToString()) >= 0)
            {
                state = ctrl.Checked ? ImageState.DisabledDown : ImageState.DisabledUp;
            }
            else if (ctrl.Focused && 
                ctrl.ImageList.Images.IndexOfKey(ImageState.FocusedDown.ToString()) >= 0 &&
                ctrl.ImageList.Images.IndexOfKey(ImageState.FocusedUp.ToString()) >= 0)
            {
                state = ctrl.Checked ? ImageState.FocusedDown : ImageState.FocusedUp;
            }
            else
            {
                state = ctrl.Checked ? ImageState.NormalDown : ImageState.NormalUp;
            }

            SetCheckBoxImageState(ctrl, state);
        }

        private static void CheckBox_MouseEnter(object sender, EventArgs e)
        {
            CheckBox ctrl = (CheckBox)sender;
            if (!ctrl.Enabled) return;

            ImageState state = ImageState.MouseOverUp;
            if (ctrl.Checked) state = ImageState.MouseOverDown;

            SetCheckBoxImageState(ctrl, state);
        }

        private static void SetCheckBoxImageState(CheckBox ctrl, ImageState state)
        {
            if (ctrl.ImageList == null) return;
            int index = ctrl.ImageList.Images.IndexOfKey(state.ToString());
            if (index < 0) return;
            ctrl.BackgroundImage = ctrl.ImageList.Images[index];
        }

#endregion

        #region ComboBox

        private static void SaveComboBox(ComboBox ctrl, XmlTextWriter writer)
        {
            writer.WriteStartElement(ctrl.Name);
            writer.WriteElementString("Type", "ComboBox");
            writer.WriteElementString("BackColor", ctrl.BackColor.Name);
            writer.WriteElementString("BackGroundImageLayout", ctrl.BackgroundImageLayout.ToString());
            writer.WriteElementString("FlatStyle", ctrl.FlatStyle.ToString());
            SaveFont(ctrl.Font, writer);
            writer.WriteElementString("ForeColor", ctrl.ForeColor.Name);
            SaveLocation(ctrl.Location, writer);
            SaveSize(ctrl.Size, writer);
            writer.WriteEndElement();
        }

        private static void RestoreComboBox(ComboBox ctrl, XmlDocument doc)
        {
            XmlNodeList matches = doc.GetElementsByTagName(ctrl.Name);
            if (matches.Count == 0) // not found
                return;

            Debug.Assert(matches.Count == 1);

            foreach (XmlNode node in matches[0].ChildNodes)
            {
                switch (node.LocalName)
                {
                    case "BackColor":
                        ctrl.BackColor = StringToColor(node.InnerText);
                        break;
                    case "BackgroundImageLayout":
                        ctrl.BackgroundImageLayout = (ImageLayout)Enum.Parse(typeof(ImageLayout), node.InnerText);
                        break;
                    case "FlatStyle":
                        ctrl.FlatStyle = (FlatStyle)Enum.Parse(typeof(FlatStyle), node.InnerText);
                        break;
                    case "Font":
                        ctrl.Font = RestoreFont(node);
                        break;
                    case "ForeColor":
                        ctrl.ForeColor = StringToColor(node.InnerText);
                        break;
                    case "Location":
                        ctrl.Location = RestoreLocation(node);
                        break;
                    case "Size":
                        ctrl.Size = RestoreSize(node);
                        break;
                }
            }
        }

        #endregion

        #region Label

        private static void SaveLabel(Label ctrl, XmlTextWriter writer)
        {
            writer.WriteStartElement(ctrl.Name);
            writer.WriteElementString("Type", "Label");
            writer.WriteElementString("AutoSize", ctrl.AutoSize.ToString());
            writer.WriteElementString("BackColor", ctrl.BackColor.Name);
            writer.WriteElementString("BackGroundImageLayout", ctrl.BackgroundImageLayout.ToString());
            SaveFont(ctrl.Font, writer);
            writer.WriteElementString("ForeColor", ctrl.ForeColor.Name);
            SaveLocation(ctrl.Location, writer);
            SaveSize(ctrl.Size, writer);
            writer.WriteElementString("Text", ctrl.Text);
            writer.WriteEndElement();
        }

        private static void RestoreLabel(Label ctrl, XmlDocument doc)
        {
            XmlNodeList matches = doc.GetElementsByTagName(ctrl.Name);
            if (matches.Count == 0) // not found
                return;

            Debug.Assert(matches.Count == 1);

            foreach (XmlNode node in matches[0].ChildNodes)
            {
                switch (node.LocalName)
                {
                    case "AutoSize":
                        ctrl.AutoSize = bool.Parse(node.InnerText);
                        break;
                    case "BackColor":
                        ctrl.BackColor = StringToColor(node.InnerText);
                        break;
                    case "BackgroundImageLayout":
                        ctrl.BackgroundImageLayout = (ImageLayout)Enum.Parse(typeof(ImageLayout), node.InnerText);
                        break;
                    case "Font":
                        ctrl.Font = RestoreFont(node);
                        break;
                    case "ForeColor":
                        ctrl.ForeColor = StringToColor(node.InnerText);
                        break;
                    case "Location":
                        ctrl.Location = RestoreLocation(node);
                        break;
                    case "Size":
                        ctrl.Size = RestoreSize(node);
                        break;
                    case "Text":
                        ctrl.Text = node.InnerText;
                        break;
                }
            }
        }

        #endregion

        #region NumericUpDown

        private static void SaveNumericUpDown(NumericUpDown ctrl, XmlTextWriter writer)
        {
            writer.WriteStartElement(ctrl.Name);
            writer.WriteElementString("Type", "NumericUpDown");
            writer.WriteElementString("AutoSize", ctrl.AutoSize.ToString());
            writer.WriteElementString("BackColor", ctrl.BackColor.Name);
            writer.WriteElementString("BorderStyle", ctrl.BorderStyle.ToString());
            SaveFont(ctrl.Font, writer);
            writer.WriteElementString("ForeColor", ctrl.ForeColor.Name);
            SaveLocation(ctrl.Location, writer);
            SaveSize(ctrl.Size, writer);
            writer.WriteEndElement();
        }

        private static void RestoreNumericUpDown(NumericUpDown ctrl, XmlDocument doc)
        {
            XmlNodeList matches = doc.GetElementsByTagName(ctrl.Name);
            if (matches.Count == 0) // not found
                return;

            Debug.Assert(matches.Count == 1);

            foreach (XmlNode node in matches[0].ChildNodes)
            {
                switch (node.LocalName)
                {
                    case "AutoSize":
                        ctrl.AutoSize = bool.Parse(node.InnerText);
                        break;
                    case "BackColor":
                        ctrl.BackColor = StringToColor(node.InnerText);
                        break;
                    case "BorderStyle":
                        ctrl.BorderStyle = (BorderStyle)Enum.Parse(typeof(BorderStyle), node.InnerText);
                        break;
                    case "Font":
                        ctrl.Font = RestoreFont(node);
                        break;
                    case "ForeColor":
                        ctrl.ForeColor = StringToColor(node.InnerText);
                        break;
                    case "Location":
                        ctrl.Location = RestoreLocation(node);
                        break;
                    case "Size":
                        ctrl.Size = RestoreSize(node);
                        break;
                }
            }
        }

        #endregion

        #region PictureBox

        private static void SavePictureBox(PictureBox ctrl, XmlTextWriter writer)
        {
            writer.WriteStartElement(ctrl.Name);
            writer.WriteElementString("Type", "PictureBox");
            writer.WriteElementString("BackColor", ctrl.BackColor.Name);
            writer.WriteElementString("BackGroundImageLayout", ctrl.BackgroundImageLayout.ToString());
            writer.WriteElementString("BorderStyle", ctrl.BorderStyle.ToString());
            SaveLocation(ctrl.Location, writer);
            SaveSize(ctrl.Size, writer);
            writer.WriteEndElement();
        }

        private static void RestorePictureBox(PictureBox ctrl, XmlDocument doc)
        {
            XmlNodeList matches = doc.GetElementsByTagName(ctrl.Name);
            if (matches.Count == 0) // not found
                return;

            Debug.Assert(matches.Count == 1);

            foreach (XmlNode node in matches[0].ChildNodes)
            {
                switch (node.LocalName)
                {
                    case "BackColor":
                        ctrl.BackColor = StringToColor(node.InnerText);
                        break;
                    case "BackgroundImageLayout":
                        ctrl.BackgroundImageLayout = (ImageLayout)Enum.Parse(typeof(ImageLayout), node.InnerText);
                        break;
                    case "Location":
                        ctrl.Location = RestoreLocation(node);
                        break;
                    case "Size":
                        ctrl.Size = RestoreSize(node);
                        break;
                    case "Text":
                        ctrl.Text = node.InnerText;
                        break;
                }
            }
        }

        #endregion

        #region RadioButton

        private static void SaveRadioButton(RadioButton ctrl, XmlTextWriter writer)
        {
            writer.WriteStartElement(ctrl.Name);
            writer.WriteElementString("Type", "RadioButton");
            writer.WriteElementString("Appearance", ctrl.Appearance.ToString());
            writer.WriteElementString("AutoSize", ctrl.AutoSize.ToString());
            writer.WriteElementString("BackColor", ctrl.BackColor.Name);
            writer.WriteElementString("BackGroundImageLayout", ctrl.BackgroundImageLayout.ToString());
            SaveFlatAppearance(ctrl.FlatAppearance, writer);
            writer.WriteElementString("FlatStyle", ctrl.FlatStyle.ToString());
            SaveFont(ctrl.Font, writer);
            writer.WriteElementString("ForeColor", ctrl.ForeColor.Name);
            SaveLocation(ctrl.Location, writer);
            SaveSize(ctrl.Size, writer);
            writer.WriteElementString("Text", ctrl.Text);
            writer.WriteElementString("UseVisualStyleBackColor", ctrl.UseVisualStyleBackColor.ToString());
            writer.WriteEndElement();
        }

        private static void RestoreRadioButton(RadioButton ctrl, XmlDocument doc)
        {
            XmlNodeList matches = doc.GetElementsByTagName(ctrl.Name);
            if (matches.Count == 0) // not found
                return;

            Debug.Assert(matches.Count == 1);

            foreach (XmlNode node in matches[0].ChildNodes)
            {
                switch (node.LocalName)
                {
                    case "Appearance":
                        ctrl.Appearance = (Appearance)Enum.Parse(typeof(Appearance), node.InnerText);
                        break;
                    case "AutoSize":
                        ctrl.AutoSize = bool.Parse(node.InnerText);
                        break;
                    case "BackColor":
                        ctrl.BackColor = StringToColor(node.InnerText);
                        break;
                    case "BackgroundImageLayout":
                        ctrl.BackgroundImageLayout = (ImageLayout)Enum.Parse(typeof(ImageLayout), node.InnerText);
                        break;
                    case "FlatAppearance":
                        foreach (XmlNode x in node.ChildNodes)
                        {
                            switch (x.LocalName)
                            {
                                case "BorderColor":
                                    ctrl.FlatAppearance.BorderColor = StringToColor(x.InnerText);
                                    break;
                                case "BorderSize":
                                    ctrl.FlatAppearance.BorderSize = int.Parse(x.InnerText);
                                    break;
                            }
                        }
                        break;
                    case "FlatStyle":
                        ctrl.FlatStyle = (FlatStyle)Enum.Parse(typeof(FlatStyle), node.InnerText);
                        break;
                    case "Font":
                        ctrl.Font = RestoreFont(node);
                        break;
                    case "ForeColor":
                        ctrl.ForeColor = StringToColor(node.InnerText);
                        break;
                    case "Location":
                        ctrl.Location = RestoreLocation(node);
                        break;
                    case "Size":
                        ctrl.Size = RestoreSize(node);
                        break;
                    case "Text":
                        ctrl.Text = node.InnerText;
                        break;
                    case "UseVisualStyleBackColor":
                        ctrl.UseVisualStyleBackColor = bool.Parse(node.InnerText);
                        break;
                }
            }
        }

        private static void SetupRadioButtonImages(RadioButton ctrl)
        {
            string skey = "";
            for (int i = 0; i < 8; i++)
            {
                string spath = path + "\\" + ctrl.TopLevelControl.Name + "\\" + ctrl.Name + "-" + i.ToString() + pic_file_ext;
                if (!skinFileExists(spath))
                    spath = path + "\\" + "Console" + "\\" + ctrl.Name + "-" + i.ToString() + pic_file_ext;
                if (skinFileExists(spath))
                {
                    Image img = loadImage(spath); // load to cache it
                    if (_image_cache_map.ContainsKey(spath))
                    {
                        skey += _image_cache_map[spath];
                    }
                }
            }
            if (!string.IsNullOrEmpty(skey))
            {
                skey += "_" + ctrl.Size.Width.ToString() + "_" + ctrl.Size.Height.ToString();
                if (!_shared_image_lists.ContainsKey(skey))
                {
                    _shared_image_lists.Add(skey, new ImageList());
                    _shared_image_lists[skey].ImageSize = ctrl.Size;
                    _shared_image_lists[skey].ColorDepth = ColorDepth.Depth32Bit;
                }
                ctrl.ImageList = _shared_image_lists[skey];

                for (int i = 0; i < 8; i++)
                {
                    string sstate = ((ImageState)i).ToString();
                    string spath = path + "\\" + ctrl.TopLevelControl.Name + "\\" + ctrl.Name + "-" + i.ToString() + pic_file_ext;
                    Image img = getImageFromFilePath(spath);
                    if (img == null)
                    {
                        spath = path + "\\" + "Console" + "\\" + ctrl.Name + "-" + i.ToString() + pic_file_ext;
                        img = getImageFromFilePath(spath);
                    }
                    if (img != null && !_shared_image_lists[skey].Images.ContainsKey(sstate))
                    {
                        img = resizeImage(img, ctrl);
                        _shared_image_lists[skey].Images.Add(sstate, img);
                    }
                }
            }
            if (ctrl.ImageList == null) ctrl.ImageList = new ImageList(); // just assign one, it wont be used as no images were found

            EventHandler handler = new EventHandler(RadioButton_StateChanged);
            ctrl.CheckedChanged -= handler; // remove handlers first to ensure they don't get added multiple times
            ctrl.CheckedChanged += handler;
            ctrl.EnabledChanged -= handler;
            ctrl.EnabledChanged += handler;
            ctrl.MouseEnter -= new EventHandler(RadioButton_MouseEnter);
            ctrl.MouseEnter += new EventHandler(RadioButton_MouseEnter);
            ctrl.MouseLeave -= handler; // Jull1ano fork: a skin with mouse-over pictures stayed lit after the mouse left
            ctrl.MouseLeave += handler;
            //MW0LGE_21d surely we want to add handlers?
            //ctrl.GotFocus += handler;
            //ctrl.GotFocus -= handler;
            //ctrl.LostFocus += handler;
            //ctrl.LostFocus -= handler;
            ctrl.GotFocus -= handler;
            ctrl.GotFocus += handler;
            ctrl.LostFocus -= handler;
            ctrl.LostFocus += handler;

            ctrl.BackgroundImage = null;
            RadioButton_StateChanged(ctrl, EventArgs.Empty);
        }

        private static void RadioButton_StateChanged(object sender, EventArgs e)
        {
            RadioButton ctrl = (RadioButton)sender;
            ImageState state = ImageState.NormalUp;
            if (!ctrl.Enabled &&
                ctrl.ImageList.Images.IndexOfKey(ImageState.DisabledDown.ToString()) >= 0 &&
                ctrl.ImageList.Images.IndexOfKey(ImageState.DisabledUp.ToString()) >= 0)
            {
                state = ctrl.Checked ? ImageState.DisabledDown : ImageState.DisabledUp;
            }
            else if (ctrl.Focused &&
                ctrl.ImageList.Images.IndexOfKey(ImageState.FocusedDown.ToString()) >= 0 &&
                ctrl.ImageList.Images.IndexOfKey(ImageState.FocusedUp.ToString()) >= 0)
            {
                if (ctrl.Checked)
                    state = ImageState.FocusedDown;
                else
                    state = ImageState.FocusedUp;
            }
            else
            {
                state = ctrl.Checked ? ImageState.NormalDown : ImageState.NormalUp;
            }

            SetRadioButtonImageState(ctrl, state);
        }

        private static void RadioButton_MouseEnter(object sender, EventArgs e)
        {
            RadioButton ctrl = (RadioButton)sender;
            if (!ctrl.Enabled) return;

            ImageState state = ImageState.MouseOverUp;
            if (ctrl.Checked) state = ImageState.MouseOverDown;

            SetRadioButtonImageState(ctrl, state);
        }

        private static void SetRadioButtonImageState(RadioButton ctrl, ImageState state)
        {
            if (ctrl.ImageList == null) return;
            int index = ctrl.ImageList.Images.IndexOfKey(state.ToString());
            if (index < 0) return;
            ctrl.BackgroundImage = ctrl.ImageList.Images[index];
        }

        #endregion

        #region TextBox

        private static void SaveTextBox(TextBox ctrl, XmlTextWriter writer)
        {
            writer.WriteStartElement(ctrl.Name);
            writer.WriteElementString("Type", "CheckBox");
            writer.WriteElementString("AutoSize", ctrl.AutoSize.ToString());
            writer.WriteElementString("BackColor", ctrl.BackColor.Name);
            writer.WriteElementString("BackGroundImageLayout", ctrl.BackgroundImageLayout.ToString());
            writer.WriteElementString("BorderStyle", ctrl.BorderStyle.ToString());
            SaveFont(ctrl.Font, writer);
            writer.WriteElementString("ForeColor", ctrl.ForeColor.Name);
            SaveLocation(ctrl.Location, writer);
            SaveSize(ctrl.Size, writer);
            writer.WriteElementString("Text", ctrl.Text);
            writer.WriteEndElement();
        }

        private static void RestoreTextBox(TextBox ctrl, XmlDocument doc)
        {
            XmlNodeList matches = doc.GetElementsByTagName(ctrl.Name);
            if (matches.Count == 0) // not found
                return;

            Debug.Assert(matches.Count == 1);

            foreach (XmlNode node in matches[0].ChildNodes)
            {
                switch (node.LocalName)
                {
                    case "AutoSize":
                        ctrl.AutoSize = bool.Parse(node.InnerText);
                        break;
                    case "BackColor":
                        ctrl.BackColor = StringToColor(node.InnerText);
                        break;
                    case "BackgroundImageLayout":
                        ctrl.BackgroundImageLayout = (ImageLayout)Enum.Parse(typeof(ImageLayout), node.InnerText);
                        break;
                    case "BorderStyle":
                        ctrl.BorderStyle = (BorderStyle)Enum.Parse(typeof(BorderStyle), node.InnerText);
                        break;
                    case "Font":
                        ctrl.Font = RestoreFont(node);
                        break;
                    case "ForeColor":
                        ctrl.ForeColor = StringToColor(node.InnerText);
                        break;
                    case "Location":
                        ctrl.Location = RestoreLocation(node);
                        break;
                    case "Size":
                        ctrl.Size = RestoreSize(node);
                        break;
                    case "Text":
                        ctrl.Text = node.InnerText;
                        break;
                }
            }
        }

        #endregion

        #region PrettyTrackBar

        private static void SavePrettyTrackBar(PrettyTrackBar ctrl, XmlTextWriter writer)
        {
            writer.WriteStartElement(ctrl.Name);
            writer.WriteElementString("Type", "PrettyTrackBar");
            writer.WriteElementString("BackColor", ctrl.BackColor.Name);
            writer.WriteElementString("BackGroundImageLayout", ctrl.BackgroundImageLayout.ToString());
            SaveLocation(ctrl.Location, writer);
            SaveSize(ctrl.Size, writer);
            writer.WriteEndElement();
        }

        private static void RestorePrettyTrackBar(PrettyTrackBar ctrl, XmlDocument doc)
        {
            XmlNodeList matches = doc.GetElementsByTagName(ctrl.Name);
            if (matches.Count == 0) // not found
                return;

            Debug.Assert(matches.Count == 1);

            foreach (XmlNode node in matches[0].ChildNodes)
            {
                switch (node.LocalName)
                {
                    case "BackColor":
                        ctrl.BackColor = StringToColor(node.InnerText);
                        break;
                    case "BackgroundImageLayout":
                        ctrl.BackgroundImageLayout = (ImageLayout)Enum.Parse(typeof(ImageLayout), node.InnerText);
                        break;
                    case "Location":
                        ctrl.Location = RestoreLocation(node);
                        break;
                    case "Size":
                        ctrl.Size = RestoreSize(node);
                        break;
                }
            }
        }

        private static void SetupPrettyTrackBarImages(PrettyTrackBar ctrl)
        {
            // load images
           // string s = path + "\\" + ctrl.TopLevelControl.Name + "\\" + ctrl.Name + "-";

            if (skinFileExists(path + "\\" + ctrl.TopLevelControl.Name + "\\" + ctrl.Name + "-" + "back" + pic_file_ext))
            {
                ctrl.BackgroundImage = loadImage(path + "\\" + ctrl.TopLevelControl.Name + "\\" + ctrl.Name + "-" + "back" + pic_file_ext);
            }
            else if (skinFileExists(path + "\\" + "Console" + "\\" + ctrl.Name + "-" + "back" + pic_file_ext))
            {
                ctrl.BackgroundImage = loadImage(path + "\\" + "Console" + "\\" + ctrl.Name + "-" + "back" + pic_file_ext);
            }
            else ctrl.BackgroundImage = null;

            //             if (skinFileExists(s + "back" + pic_file_ext))
            //                 ctrl.BackgroundImage = /*Image.FromFile*/loadImage(s + "back" + pic_file_ext);
            //             else ctrl.BackgroundImage = null;

            if (skinFileExists(path + "\\" + ctrl.TopLevelControl.Name + "\\" + ctrl.Name + "-" + "head" + pic_file_ext))
            {
                ctrl.HeadImage = loadImage(path + "\\" + ctrl.TopLevelControl.Name + "\\" + ctrl.Name + "-" + "head" + pic_file_ext);
            }
            else if (skinFileExists(path + "\\" + "Console" + "\\" + ctrl.Name + "-" + "head" + pic_file_ext))
            {             
                ctrl.HeadImage = loadImage(path + "\\" + "Console" + "\\" + ctrl.Name + "-" + "head" + pic_file_ext);
            }
            else ctrl.HeadImage = null;

           // ctrl.HeadImage = skinFileExists(s + "head" + pic_file_ext) ? /*Image.FromFile*/loadImage(s + "head" + pic_file_ext) : null;

            ctrl.Invalidate();
        }

        #endregion

        #endregion

        #region Utility

        private static void SaveSize(Size s, XmlTextWriter writer)
        {
            writer.WriteStartElement("Size");
            writer.WriteElementString("Width", HighDpi.Unpx(s.Width).ToString()); // Jull1ano fork: skins hold 1x pixels
            writer.WriteElementString("Height", HighDpi.Unpx(s.Height).ToString());
            writer.WriteEndElement();
        }

        private static Size RestoreSize(XmlNode node)
        {
            Size s = new Size(0, 0);
            foreach (XmlNode x in node.ChildNodes)
            {
                switch (x.LocalName)
                {
                    case "Width":
                        s.Width = HighDpi.Px(int.Parse(x.InnerText)); // Jull1ano fork: skins hold 1x pixels
                        break;
                    case "Height":
                        s.Height = HighDpi.Px(int.Parse(x.InnerText));
                        break;
                }
            }
            return s;
        }

        private static void SaveFont(Font f, XmlTextWriter writer)
        {
            writer.WriteStartElement("Font");
            writer.WriteElementString("FontFamily", f.FontFamily.Name);
            writer.WriteElementString("Size", f.Size.ToString());
            writer.WriteElementString("Bold", f.Bold.ToString());
            writer.WriteElementString("Italic", f.Italic.ToString());
            writer.WriteElementString("Underline", f.Underline.ToString());
            writer.WriteEndElement();
        }

        private static Font RestoreFont(XmlNode node)
        {
            string family = "Arial";
            float size = 8.25f;
            bool bold = false, italic = false, underline = false;

            foreach (XmlNode x in node.ChildNodes)
            {
                switch (x.LocalName)
                {
                    case "FontFamily":
                        family = x.InnerText;
                        break;
                    case "Size":
                        size = float.Parse(x.InnerText);
                        break;
                    case "Bold":
                        bold = bool.Parse(x.InnerText);
                        break;
                    case "Italic":
                        italic = bool.Parse(x.InnerText);
                        break;
                    case "Underline":
                        underline = bool.Parse(x.InnerText);
                        break;
                }
            }

            FontStyle style = FontStyle.Regular;
            if (bold) style |= FontStyle.Bold;
            if (italic) style |= FontStyle.Italic;
            if (underline) style |= FontStyle.Underline;
            return new Font(family, size, style);
        }

        private static void SaveLocation(Point p, XmlTextWriter writer)
        {
            writer.WriteStartElement("Location");
            writer.WriteElementString("X", HighDpi.Unpx(p.X).ToString()); // Jull1ano fork: skins hold 1x pixels
            writer.WriteElementString("Y", HighDpi.Unpx(p.Y).ToString());
            writer.WriteEndElement();
        }

        private static Point RestoreLocation(XmlNode node)
        {
            Point p = new Point();
            foreach (XmlNode x in node.ChildNodes)
            {
                switch (x.LocalName)
                {
                    case "X":
                        p.X = HighDpi.Px(int.Parse(x.InnerText)); // Jull1ano fork: skins hold 1x pixels
                        break;
                    case "Y":
                        p.Y = HighDpi.Px(int.Parse(x.InnerText));
                        break;
                }
            }
            return p;
        }

        private static void SaveFlatAppearance(FlatButtonAppearance fa, XmlTextWriter writer)
        {
            writer.WriteStartElement("FlatAppearance");
            writer.WriteElementString("BorderColor", fa.BorderColor.Name);
            writer.WriteElementString("BorderSize", fa.BorderSize.ToString());
            writer.WriteEndElement();
        }

        private static Color StringToColor(string s)
        {
            Color c = Color.FromName(s);
            if(!c.IsKnownColor)
                c = Color.FromArgb(int.Parse(s, NumberStyles.HexNumber));
            return c;
        }

        private static void SetBackgroundImage(Control c)
        {
            Image objImg;

            string ctrl_name = c.Name;            

            if (skinFileExists(path + "\\" + c.TopLevelControl.Name + "\\" + ctrl_name + pic_file_ext))
                objImg = loadImage(path + "\\" + c.TopLevelControl.Name + "\\" + ctrl_name + pic_file_ext);
            else if (skinFileExists(path + "\\" + "Console" + "\\" + ctrl_name + pic_file_ext))
                objImg = loadImage(path + "\\" + "Console" + "\\" + ctrl_name + pic_file_ext);
            else objImg = null;

            bool pnlDisplayControl = ctrl_name.Equals("pnlDisplay");
            if (pnlDisplayControl && objImg == null)
            {
                // [2.10.3.9]MW0LGE
                // look for image called picDisplay instead, as we have moved from picDisplay to pnlDisplay
                ctrl_name = "picDisplay";

                if (skinFileExists(path + "\\" + c.TopLevelControl.Name + "\\" + ctrl_name + pic_file_ext))
                    objImg = loadImage(path + "\\" + c.TopLevelControl.Name + "\\" + ctrl_name + pic_file_ext);
                else if (skinFileExists(path + "\\" + "Console" + "\\" + ctrl_name + pic_file_ext))
                    objImg = loadImage(path + "\\" + "Console" + "\\" + ctrl_name + pic_file_ext);
                else objImg = null;
            }

            if (pnlDisplayControl) // special case
            {
                m_objConsole.PnlDisplayBackgroundImage = objImg;
            }
            else
            {
                c.BackgroundImage = objImg;
            }
        }
        //[2.10.3.6]MW0LGE cache based on hash of image
        //nothing clears this, but who changes through lots of skins
        private static Dictionary<string, Image> _image_cache = new Dictionary<string, Image>();
        private static Dictionary<string, string> _image_cache_map = new Dictionary<string, string>();
        private static Image loadImage(string path)
        {
            //[2.10.2.2] MW0LGE
            //notes: Image.LoadFile leaves open file handles, until app is closed, meaning skins can not be deleted.
            //They get released when the images in each ImageList are removed or .clear() however there were some left over from time to time.
            //Solved by using this bitmap hack.
            // Jull1ano fork: the cache key is the MD5 of the file's bytes as they are, and the picture is decoded only
            // when it is not cached yet. Before, every picture was decoded, re-encoded as PNG and then hashed at every
            // skin load: 3.4 s for a skin of 1289 pictures at 200 % (0.6 s for OE3IDE-TheBlue), now a fraction of it.

            Image img;
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                string hash;
                using (MD5 md5 = MD5.Create())
                    hash = BitConverter.ToString(md5.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();

                if (_image_cache.TryGetValue(hash, out img))
                {
                    _image_cache_map[path] = hash;
                    return img;
                }

                using (MemoryStream ms = new MemoryStream(bytes))
                using (Image imgFile = Image.FromStream(ms))
                    img = new Bitmap(imgFile);
                _image_cache[hash] = img;
                _image_cache_map[path] = hash;
            }
            catch (Exception)
            {
                img = null;
            }
            return img;
        }
        // Jull1ano fork: a skin load checked each picture's file on disk (3930 checks, 148 ms for AetherSDR Style at
        // start); now the skin folder is listed once per load and other paths are checked on disk as before.
        // (Decoding the pictures on other threads was tried: GDI+ decodes under one lock, and many threads at the load
        // or one thread from the start made the start 2.6 to 4.7 s slower.)
        private static HashSet<string> _skinFiles;  // full paths in this load's skin folder
        private static string _skinFilesRoot = "";

        private static string forkFull(string p)
        {
            try { return Path.GetFullPath(p); } catch { return p; }
        }

        private static bool skinFileExists(string p)
        {
            if (_skinFiles != null && !string.IsNullOrEmpty(p))
            {
                string full = forkFull(p);
                if (full.StartsWith(_skinFilesRoot, StringComparison.OrdinalIgnoreCase)) return _skinFiles.Contains(full);
            }
            return File.Exists(p);
        }

        private static void forkListSkin(string formName)
        {
            _skinFiles = null;
            try
            {
                string root = forkFull(path).TrimEnd('\\');
                if (!Directory.Exists(root)) return;
                _skinFilesRoot = root + "\\";
                _skinFiles = new HashSet<string>(Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories), StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                _skinFiles = null;
                HighDpi.Log("skin list: " + ex.Message);
            }
        }

        private static Image getImageFromFilePath(string path)
        {
            if (!_image_cache_map.ContainsKey(path)) return null;
            string hash = _image_cache_map[path];
            if (!_image_cache.ContainsKey(hash)) return null;
            return _image_cache[hash];
        }
        private static string computeHashFromImage(Image image)
        {
            //byte[] imageBytes = imageToByteArray(image);
            //using (SHA256 sha256 = SHA256.Create())
            //{
            //    byte[] hashBytes = sha256.ComputeHash(imageBytes);
            //    StringBuilder hashStringBuilder = new StringBuilder();
            //    foreach (byte b in hashBytes)
            //    {
            //        hashStringBuilder.Append(b.ToString("x2"));
            //    }
            //    return hashStringBuilder.ToString();
            //}

            //[2.10.3.9]MW0LGE change to md5
            using (MemoryStream ms = new MemoryStream())
            {
                image.Save(ms, image.RawFormat);
                ms.Position = 0;
                using (MD5 md5 = MD5.Create())
                {
                    Byte[] hashBytes = md5.ComputeHash(ms);
                    return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
                }
            }
        }
        //private static byte[] imageToByteArray(Image image)
        //{
        //    using (MemoryStream memoryStream = new MemoryStream())
        //    {
        //        image.Save(memoryStream, ImageFormat.Png);
        //        return memoryStream.ToArray();
        //    }
        //}
        #endregion

        private static Image resizeImage(Image image, Control c)
        {
            // Jull1ano fork: upstream drew a resized copy here and then returned the original image anyway (the
            // ImageList scales it to its ImageSize); the wasted bicubic draw per picture is gone, the result is the same
            if (c.ClientSize.Width == 0 || c.ClientSize.Width == 0) return null;
            if (image != null && ForkFit.Contains(c) && (image.Width != c.Width || image.Height != c.Height))
                return forkNineSlice(image, c.Width, c.Height);
            return image;
        }

        // Jull1ano fork: buttons the console made narrower or wider after the skin was applied (console.forkGaps: one gap
        // between neighbours) get their pictures cut to the new size: the ends (rounded corners, the side edges) kept
        // pixel for pixel, only the middle squeezed or stretched. Before, the ImageList kept the old size and drew it
        // centred, the side edges cut off (user, 2026-11-14: "the vertical stroke margins of the buttons are clipped").
        public static readonly HashSet<Control> ForkFit = new HashSet<Control>();

        public static void ForkRefit(Control c)
        {
            if (c == null || string.IsNullOrEmpty(path) || c.TopLevelControl == null) return;
            try
            {
                if (c.Parent is ucQuickRecall qr) { SetupQuickRecallImages(qr); return; } // its arrows are drawn at their size
                if (c is Button b) { if (b.ImageList != null && b.ImageList.Images.Count > 0) SetupButtonImages(b); }
                else if (c is CheckBox cb) { if (cb.Appearance == Appearance.Button && cb.ImageList != null && cb.ImageList.Images.Count > 0) SetupCheckBoxImages(cb); }
                else if (c is RadioButton rb) { if (rb.Appearance == Appearance.Button && rb.ImageList != null && rb.ImageList.Images.Count > 0) SetupRadioButtonImages(rb); }
                c.Invalidate();
            }
            catch (Exception ex) { HighDpi.Log("refit " + c.Name + ": " + ex.Message); }
        }

        // the picture to the control's height first (its proportions kept); the ends (corners, side edges) pixel for pixel;
        // the plain middle of the frame stretched or squeezed from one column beside the left end; the icon / label in
        // the middle drawn over it at its own proportions, centred (only made smaller, evenly, when it does not fit) -
        // before, the whole middle was squeezed with it: Power's circle an upright oval, "RX2" narrow (user, 2026-12-02)
        private static Image forkNineSlice(Image img, int w, int h)
        {
            System.Drawing.Bitmap scaled = null;
            try
            {
                Image src = img;
                int sw = Math.Max(1, (int)Math.Round(img.Width * (double)h / img.Height));
                if (img.Height != h)
                {
                    scaled = new System.Drawing.Bitmap(sw, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(scaled))
                    {
                        g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                        g.DrawImage(img, new Rectangle(0, 0, sw, h));
                    }
                    src = scaled;
                }
                int e = Math.Min((int)Math.Round(h * 0.3), Math.Min(sw, w) / 2 - 1); // covers the corner radius and the edge
                if (e < 1) return img;
                System.Drawing.Bitmap dst = new System.Drawing.Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(dst))
                using (System.Drawing.Imaging.ImageAttributes ia = new System.Drawing.Imaging.ImageAttributes())
                {
                    ia.SetWrapMode(System.Drawing.Drawing2D.WrapMode.TileFlipXY); // no bleed at the cuts
                    g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                    g.DrawImage(src, new Rectangle(0, 0, e, h), 0, 0, e, h, GraphicsUnit.Pixel, ia);
                    g.DrawImage(src, new Rectangle(w - e, 0, e, h), sw - e, 0, e, h, GraphicsUnit.Pixel, ia);
                    int mw = w - 2 * e, smw = sw - 2 * e;
                    if (mw > 0 && smw > 0)
                    {
                        // the frame's plain middle: one column (face, top and bottom edge) across
                        g.DrawImage(src, new Rectangle(e, 0, mw, h), e, 0, 1, h, GraphicsUnit.Pixel, ia);
                        // the content (inside the top and bottom edge) at its own proportions, centred
                        int m = Math.Max(1, (int)Math.Round(h * 0.15));
                        int ch = h - 2 * m;
                        if (ch > 0)
                        {
                            double k = Math.Min(1.0, (double)mw / smw);
                            int dw = Math.Max(1, (int)Math.Round(smw * k)), dh = Math.Max(1, (int)Math.Round(ch * k));
                            int dx = e + (mw - dw) / 2, dy = (h - dh) / 2;
                            if (k < 1.0)
                            {
                                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                            }
                            g.DrawImage(src, new Rectangle(dx, dy, dw, dh), e, m, smw, ch, GraphicsUnit.Pixel, ia);
                        }
                    }
                }
                return dst;
            }
            catch { return img; }
            finally { if (scaled != null) scaled.Dispose(); }
        }
    }
}
