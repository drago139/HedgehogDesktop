using System;
using System.Drawing;
using System.Windows.Forms;

internal sealed class SecretCodeDialog : Form
{
    readonly TextBox input=new TextBox();
    readonly Label status=new Label();

    internal string EnteredCode {get {return input.Text;}}
    internal SecretCodeAction Action {get;private set;}

    internal SecretCodeDialog()
    {
        Text="Secret code";
        FormBorderStyle=FormBorderStyle.FixedDialog;
        StartPosition=FormStartPosition.CenterScreen;
        MaximizeBox=false;MinimizeBox=false;ShowInTaskbar=false;TopMost=true;
        ClientSize=new Size(320,138);
        Font=new Font("Segoe UI",9.5f);

        Label prompt=new Label();
        prompt.Text="Enter secret code:";
        prompt.SetBounds(14,12,292,20);
        Controls.Add(prompt);

        input.Font=new Font("Segoe UI Emoji",14f);
        input.SetBounds(14,36,292,34);
        input.TextChanged+=delegate {if(status.Visible)status.Visible=false;};
        Controls.Add(input);

        status.ForeColor=Color.Firebrick;
        status.Text="Unknown code";
        status.Visible=false;
        status.SetBounds(14,74,292,18);
        Controls.Add(status);

        Button ok=new Button();
        ok.Text="OK";
        ok.SetBounds(146,98,76,28);
        ok.Click+=delegate {TryAccept();};
        Controls.Add(ok);

        Button cancel=new Button();
        cancel.Text="Cancel";
        cancel.DialogResult=DialogResult.Cancel;
        cancel.SetBounds(230,98,76,28);
        Controls.Add(cancel);

        AcceptButton=ok;
        CancelButton=cancel;
    }

    void TryAccept()
    {
        SecretCodeAction parsed=SecretCode.Parse(input.Text);
        if(parsed!=SecretCodeAction.Unknown)
        {
            Action=parsed;
            DialogResult=DialogResult.OK;
            Close();
            return;
        }
        status.Visible=true;
        input.SelectAll();
        input.Focus();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Activate();
        input.Focus();
    }
}
