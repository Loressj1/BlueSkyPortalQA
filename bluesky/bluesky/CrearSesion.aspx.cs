using System;
using System.Configuration;
using System.Web.UI;
using MySql.Data.MySqlClient;
using BCrypt.Net;

namespace bluesky
{
    public partial class CrearSesion : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {

        }


        protected void btnRegister_Click(object sender, EventArgs e)
        {
            try
            {
                // Obtener y preparar datos
                int rut = int.Parse(txtRut.Text.Trim());
                string dv = txtDv.Text.Trim().ToUpper();
                string nombres = txtUsuario.Text.Trim().ToUpper();
                string apPat = txtApellidoPaterno.Text.Trim().ToUpper();
                string apMat = string.IsNullOrWhiteSpace(txtApellidoMaterno.Text) ? null : txtApellidoMaterno.Text.Trim().ToUpper();
                string sexo = ltSexo.SelectedValue;
                string mail = txtEmail.Text.Trim().ToUpper();
                string dir = string.IsNullOrWhiteSpace(txtDireccion.Text) ? null : txtDireccion.Text.Trim().ToUpper();
                string fono = txtCelular.Text.Trim();
                DateTime nac = DateTime.Parse(txtFechaNaci.Text);
                string hash = BCrypt.Net.BCrypt.HashPassword(txtUsuclave.Text.Trim(), workFactor: 12);

                string cs = ConfigurationManager.ConnectionStrings["MySqlConn"].ConnectionString;

                 string sql = @"
INSERT INTO usuario
  (persrut, persdv, persnombre, perspatern, persmatern,
   perssexo, persemail, persdireccion, persfono, persnacimiento,
   usuclave, rol_id)
VALUES
  (@rut, @dv, @nombres, @apPat, @apMat,
   @sexo, @mail, @dir, @fono, @nac,
   @hash, 2);";

                using (var cn = new MySqlConnection(cs))
                using (var cmd = new MySqlCommand(sql, cn))
                {
                    cn.Open();
                    cmd.Parameters.AddWithValue("@rut", rut);
                    cmd.Parameters.AddWithValue("@dv", dv);
                    cmd.Parameters.AddWithValue("@nombres", nombres);
                    cmd.Parameters.AddWithValue("@apPat", apPat);
                    cmd.Parameters.AddWithValue("@apMat", (object)apMat ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@sexo", sexo);
                    cmd.Parameters.AddWithValue("@mail", mail);
                    cmd.Parameters.AddWithValue("@dir", (object)dir ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@fono", fono);
                    cmd.Parameters.AddWithValue("@nac", nac);
                    cmd.Parameters.AddWithValue("@hash", hash);

                    cmd.ExecuteNonQuery();

                    Session["Username"] = nombres;

                    string safeName = System.Web.HttpUtility.JavaScriptStringEncode(nombres);
                    ScriptManager.RegisterStartupScript(this, GetType(), "signupOk",
                        $"alert('¡Cuenta creada exitosamente! Bienvenido/a, {safeName}'); window.location='Default.aspx';", true);
                }
            }
            catch (MySqlException ex)
            {
                ScriptManager.RegisterStartupScript(this, GetType(), "alert",
                    $"alert('Error al registrar: {ex.Message}');", true);
            }
            catch (Exception ex)
            {
                ScriptManager.RegisterStartupScript(this, GetType(), "alert",
                    $"alert('Error general: {ex.Message}');", true);
            }
        }

        protected void btnVolverInicio_Click(object sender, EventArgs e)
        {
            Response.Redirect("~/Default.aspx");
        }
    }
}
