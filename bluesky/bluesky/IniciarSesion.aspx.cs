using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using MySql.Data.MySqlClient;

namespace bluesky
{
    public partial class IniciarSesion : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
        }

        protected void btnLogin_Click(object sender, EventArgs e)
        {
            string user = (txtUser.Text ?? "").Trim();
            string pass = (txtPass.Text ?? "").Trim();

            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
            {
                ScriptManager.RegisterStartupScript(this, GetType(), "alert", "alert('Debes ingresar usuario y contraseña.');", true);
                return;
            }

            string cs = ConfigurationManager.ConnectionStrings["MySqlConn"].ConnectionString;

            // Normaliza posible RUT: solo dígitos (sin puntos/guión)
            string rutDigits = Regex.Replace(user, @"\D", ""); // "12.345.678-9" -> "123456789"

            // Consulta: login por email exacto O por RUT normalizado
            // Nota: comparamos RUT como texto y lo normalizamos en SQL para evitar conversiones de tipo.
            string sql = @"
    SELECT
        persrut,
        persnombre,
        perspatern,
        persmatern,
        rol_id,
        usuclave
    FROM usuario
    WHERE persemail = @mail
       OR REPLACE(REPLACE(persrut, '.', ''), '-', '') = @rutDigits
    LIMIT 1;";

            try
            {
                using (var cn = new MySqlConnection(cs))
                using (var cmd = new MySqlCommand(sql, cn))
                {
                    cmd.Parameters.Add("@mail", MySqlDbType.VarChar).Value = user;
                    cmd.Parameters.Add("@rutDigits", MySqlDbType.VarChar).Value = rutDigits;

                    cn.Open();

                    using (var rd = cmd.ExecuteReader())
                    {
                        if (!rd.Read())
                        {
                            ScriptManager.RegisterStartupScript(this, GetType(), "alert", "alert('Usuario no encontrado.');", true);
                            return;
                        }

                        // Datos
                        string persrut = rd["persrut"]?.ToString() ?? "";
                        string nombre = rd["persnombre"]?.ToString() ?? "";
                        string patern = rd["perspatern"]?.ToString() ?? "";
                        string matern = rd["persmatern"]?.ToString() ?? "";
                        string hash = rd["usuclave"]?.ToString() ?? "";


                        int rol = rd["rol_id"] != DBNull.Value ? Convert.ToInt32(rd["rol_id"]) : 0;


                        // Verificación de contraseña
                        // Asegúrate de que usuclave almacena un hash BCrypt. Si guardaste texto plano, reemplaza esta línea por (pass == hash).
                        bool ok = !string.IsNullOrEmpty(hash) && BCrypt.Net.BCrypt.Verify(pass, hash);
                        if (!ok)
                        {
                            ScriptManager.RegisterStartupScript(this, GetType(), "alert", "alert('Contraseña incorrecta.');", true);
                            return;
                        }

                        // Sesión (usa persrut como ID porque es tu PK)
                        Session["USUARIO_ID"] = persrut;
                        Session["PersRut"] = persrut; //reseña
                        Session["Username"] = $"{nombre} {patern}".Trim();
                        Session["Rol"] = rol;
                        Session["TEST"] = "OK_SESSION";



                        string safeName = HttpUtility.JavaScriptStringEncode($"{nombre} {patern}".Trim());
                        ScriptManager.RegisterStartupScript(this, GetType(), "ok",
                            $"alert('¡Bienvenido, {safeName}!'); window.location='Default.aspx';", true);
                    }
                }
            }
            catch (MySqlException ex)
            {
                // Loguea ex si tienes logging
                ScriptManager.RegisterStartupScript(this, GetType(), "alert",
                    "alert('Ocurrió un error al iniciar sesión. Inténtalo nuevamente.');", true);
            }
        }


        protected void btnVolverInicio_Click(object sender, EventArgs e)
        {
            Response.Redirect("~/Default.aspx");
        }
    }
}

