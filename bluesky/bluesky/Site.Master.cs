using System;
using System.Web;
using System.Web.UI;

namespace bluesky
{
    public partial class SiteMaster : MasterPage
    {
        public bool UsarMenuBasico { get; set; } = false;
        public bool OcultarMenus { get; set; } = false;

        protected void Page_Load(object sender, EventArgs e)
        {
            // === Estado de sesión / login ===
            var username = Session["Username"] as string;
            bool logged = !string.IsNullOrEmpty(username);

            phLoggedIn.Visible = logged;
            phLoggedOut.Visible = !logged;

            // Muy importante: encodear lo que viene de sesión/BD
            litUserName.Text = logged ? (" " + HttpUtility.HtmlEncode(username)) : string.Empty;

            // === Panel de administrador: SOLO por sesión ===
            bool esAdmin = (Session["Rol"] != null && Convert.ToInt32(Session["Rol"]) == 1);
            if (liAdminToggle != null) liAdminToggle.Visible = esAdmin;
            if (adminSidePanel != null) adminSidePanel.Visible = esAdmin;

            // === Menú principal según flags expuestos ===
            if (ulMenu != null) ulMenu.Visible = !OcultarMenus;

            if (phMenuPrincipal != null)
                phMenuPrincipal.Visible = !UsarMenuBasico && !OcultarMenus;

            if (phMenuBasico != null)
                phMenuBasico.Visible = UsarMenuBasico && !OcultarMenus;

            // === Footer: ocultar secciones específicas cuando UsarMenuBasico ===
            if (UsarMenuBasico)
            {
                if (phInfoContacto != null) phInfoContacto.Visible = false; // Información de contacto
                if (phBoletin != null) phBoletin.Visible = false;           // Suscríbete al boletín
                if (phMapa != null) phMapa.Visible = false;                 // Mapa

            }
        }

        protected void lnkLogout_Click(object sender, EventArgs e)
        {
            Session.Clear();
            Session.Abandon();
            Response.Redirect("~/Default.aspx");
        }
    }
}
