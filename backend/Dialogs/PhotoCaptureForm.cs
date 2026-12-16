using NTA_CRMS.UI;
using NTA_CRMS.UI.Camera;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>What the photo dialog decided: a new photo (a square JPEG), or removing the current one.</summary>
internal sealed record PhotoChoice(byte[]? Jpeg, bool Remove);

/// <summary>
/// Takes an athlete's photo with the PC's camera (webcam or built-in), or picks a picture file. The camera
/// turns on when the window opens and off when it closes. The photo kept is the centre square, 600 × 600.
/// Consent is required before the photo can be used (most athletes are minors). Nothing is saved here:
/// the caller saves the choice (at once from the profile, or with the enrollment when registering).
/// </summary>
public partial class PhotoCaptureForm : Form
{
    private byte[]? _jpeg;
    private bool _remove;

    private PhotoCaptureForm(string athleteName, Image? current, bool canRemove)
    {
        InitializeComponent();
        Skin.Attach(this);
        UiKit.Primary(btnUse, btnTake);
        UiKit.Secondary(btnFile, btnSwitch, btnCancel);
        UiKit.DangerButton(btnRemove);
        lblHint.ForeColor = UiKit.Muted;
        lblPreview.ForeColor = UiKit.Brand;
        if (Skin.On) Skin.SetRole(lblPreview, Role.Eyebrow);
        Text = string.IsNullOrWhiteSpace(athleteName) ? "Athlete photo" : $"Photo — {athleteName}";
        preview.Initials = AthletePortrait.InitialsOf(athleteName);
        if (current is not null)
        {
            preview.Picture = current;
            lblPreview.Text = "CURRENT PHOTO";
        }
        btnRemove.Visible = canRemove && current is not null;
        PageHelp.Attach(btnHelp, "Take photo keeps what the camera shows (the centre square). Choose file uses a picture from this PC instead." + Environment.NewLine +
            "The photo is stored in the club's cloud photo storage, and appears on the athlete's profile and at check-in, so staff can see who is checking in. " +
            "It is kept only with the athlete's (or the guardian's) consent.");
        camera.StatusChanged += (state, text) =>
        {
            btnTake.Enabled = state == CameraState.Running;
            if (state == CameraState.Failed) ShowHint(text + " You can choose a picture file instead.", problem: true);
            else if (state == CameraState.Running && _jpeg is null)
                ShowHint((text.Length > 0 ? text + " " : "") + "Centre the face in the circle and click Take photo, or choose a picture file.", problem: false);
            else if (state == CameraState.Running && text.Length > 0) ShowHint(text, problem: false);
        };
        btnTake.Enabled = false;
        Shown += (_, _) => camera.Start(LastCamera);
        FormClosing += (_, _) =>
        {
            if (camera.IsRunning) LastCamera = camera.CameraIndex;
            camera.Stop();   // the camera light goes out with the window
        };
    }

    /// <summary>The camera used last time (a PC with two cameras keeps the one staff switched to).</summary>
    private static int LastCamera { get; set; }

    /// <summary>Opens the dialog; null when cancelled.</summary>
    internal static PhotoChoice? Ask(IWin32Window owner, string athleteName, Image? current, bool canRemove)
    {
        using var form = new PhotoCaptureForm(athleteName, current, canRemove);
        return form.ShowDialog(owner) == DialogResult.OK ? new PhotoChoice(form._remove ? null : form._jpeg, form._remove) : null;
    }

    private void ShowHint(string text, bool problem)
    {
        lblHint.Text = text;
        lblHint.ForeColor = problem ? UiKit.Danger : UiKit.Muted;
    }

    private void UsePhoto(byte[] jpeg, string how)
    {
        _jpeg = jpeg;
        using var bitmap = PhotoImage.Load(jpeg);
        preview.Picture = bitmap;
        lblPreview.Text = "PHOTO TO KEEP";
        ShowHint($"{how} Tick the consent box, then click Use photo." + (camera.IsRunning ? " Take photo again to replace it." : ""), problem: false);
        RefreshButtons();
    }

    private void RefreshButtons() => btnUse.Enabled = _jpeg is not null && chkConsent.Checked;

    private void btnTake_Click(object? sender, EventArgs e)
    {
        using var frame = camera.TakeFrame();
        if (frame is null)
        {
            ShowHint("The camera isn't showing a picture yet. Wait a moment, or choose a picture file.", problem: true);
            return;
        }
        UsePhoto(PhotoImage.FromFrame(frame), "Photo taken.");
    }

    private void btnFile_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog { Title = "Choose the athlete's photo (JPG, PNG or BMP)", Filter = PhotoImage.FileFilter, CheckFileExists = true, DereferenceLinks = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var (jpeg, error) = PhotoImage.FromFile(dialog.FileName);
        if (jpeg is null)
        {
            ShowHint(error ?? "That file could not be used.", problem: true);
            return;
        }
        UsePhoto(jpeg, "Picture loaded (centre square).");
    }

    private void btnSwitch_Click(object? sender, EventArgs e) => camera.NextCamera();

    private void chkConsent_CheckedChanged(object? sender, EventArgs e) => RefreshButtons();

    private void btnUse_Click(object? sender, EventArgs e)
    {
        if (_jpeg is null || !chkConsent.Checked) return;
        DialogResult = DialogResult.OK;
        Close();
    }

    private void btnRemove_Click(object? sender, EventArgs e)
    {
        if (!UiKit.Confirm(this, "Remove this athlete's photo? It is deleted from the club's photo storage too.", "Remove photo")) return;
        _remove = true;
        DialogResult = DialogResult.OK;
        Close();
    }
}
