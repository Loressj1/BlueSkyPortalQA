using MySql.Data.MySqlClient;
using System;
using System.Configuration;
using System.Data;
using System.Web.UI;

namespace bluesky
{
    public partial class Default : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                // Mantiene compatibilidad con cualquier página que use PersRut
                var userId = Session["USUARIO_ID"] as string;
                if (userId != null && Session["PersRut"] == null)
                    Session["PersRut"] = userId;

                CargarResenas();
            }
        }

        private void CargarResenas()
        {
            try
            {
                string cs = ConfigurationManager.ConnectionStrings["MySqlConn"].ConnectionString;

                using (var cn = new MySqlConnection(cs))
                using (var cmd = new MySqlCommand(
                    @"SELECT  
                  r.nombre_publico,
                  r.texto,
                  r.puntaje,
                  u.perssexo AS perssexo,
                  r.fecha
              FROM resena r
              LEFT JOIN usuario u ON r.persrut = u.persrut
              ORDER BY r.fecha DESC
              LIMIT 3;", cn))
                {
                    cn.Open();
                    using (var dr = cmd.ExecuteReader())
                    {
                        DataTable dt = new DataTable();
                        dt.Load(dr);

                        rptResenas.DataSource = dt;
                        rptResenas.DataBind();
                    }
                }
            }
            catch (Exception ex)
            {
            }
        }


        protected string GetAvatar(object sexoObj)
        {
            string sexo = (sexoObj ?? "").ToString().Trim().ToUpperInvariant();

            if (sexo == "F")
                return ResolveUrl("~/images/resenas/avatarFemenino.png");

            if (sexo == "M")
                return ResolveUrl("~/images/resenas/avatarMasculino.jfif");

            return ""; // Si no es M o F, no retorna avatar
        }

        private bool UsuarioTieneIntento(string persrut)
        {
            string cs = ConfigurationManager.ConnectionStrings["MySqlConn"].ConnectionString;

            using (var cn = new MySqlConnection(cs))
            using (var cmd = new MySqlCommand(
                "SELECT 1 FROM intento_evaluacion WHERE persrut = @rut LIMIT 1", cn))
            {
                cmd.Parameters.AddWithValue("@rut", persrut);
                cn.Open();
                var res = cmd.ExecuteScalar();
                return res != null;
            }
        }

        protected void btnExplorarCursos_Click(object sender, EventArgs e)
        {
            if (Session["Username"] == null)
            {
                string script = "if (confirm('Debes iniciar sesión para acceder a los cursos. ¿Deseas hacerlo ahora?')) " +
                                "{ window.location.href='IniciarSesion.aspx'; }";
                ClientScript.RegisterStartupScript(this.GetType(), "alertLogin", script, true);
                return;
            }
            Response.Redirect("~/Cursos.aspx");
        }


        protected void btnPublicarResena_Click(object sender, EventArgs e)
        {
            // 1) Validar sesión
            string rut = Session["USUARIO_ID"] as string;
            if (string.IsNullOrEmpty(rut))
                rut = Session["PersRut"] as string;

            if (string.IsNullOrEmpty(rut))
            {
                ClientScript.RegisterStartupScript(this.GetType(), "noSesion",
                    "alert('Debes iniciar sesión para publicar una reseña.');", true);
                return;
            }

            // 2) Validar que tenga al menos un intento en algún curso
            if (!UsuarioTieneIntento(rut))
            {
                ClientScript.RegisterStartupScript(this.GetType(), "sinIntentos",
                    "alert('Debes tener al menos un intento en un curso antes de publicar una reseña.');", true);
                return;
            }

            // 3) Validar campos del formulario
            // Nombre en UPPERCASE
            string nombre = (txtNombrePublico.Text ?? string.Empty).Trim().ToUpper();
            string texto = (txtTextoResena.Text ?? string.Empty).Trim();
            string puntajeStr = ddlPuntaje.SelectedValue;

            if (string.IsNullOrEmpty(nombre) || string.IsNullOrEmpty(texto) || string.IsNullOrEmpty(puntajeStr))
            {
                ClientScript.RegisterStartupScript(this.GetType(), "faltan",
                    "alert('Completa todos los campos de la reseña.');", true);
                return;
            }

            // Seguridad extra: cortar a 100 por si acaso
            const int MAX_LEN = 100;
            if (texto.Length > MAX_LEN)
            {
                // Opción 1: bloquear y avisar
                ClientScript.RegisterStartupScript(this.GetType(), "largoMax",
                    "alert('La reseña no puede superar los 100 caracteres.');", true);
                return;

            }

            if (!int.TryParse(puntajeStr, out int puntaje) || puntaje < 1 || puntaje > 5)
            {
                ClientScript.RegisterStartupScript(this.GetType(), "puntajeInvalido",
                    "alert('La calificación seleccionada no es válida.');", true);
                return;
            }

            // 4) Insertar reseña
            string cs = ConfigurationManager.ConnectionStrings["MySqlConn"].ConnectionString;

            using (var cn = new MySqlConnection(cs))
            using (var cmd = new MySqlCommand(
                "INSERT INTO resena (persrut, nombre_publico, texto, puntaje) " +
                "VALUES (@rut, @nombre, @texto, @puntaje)", cn))
            {
                cmd.Parameters.AddWithValue("@rut", rut);
                cmd.Parameters.AddWithValue("@nombre", nombre); 
                cmd.Parameters.AddWithValue("@texto", texto);
                cmd.Parameters.AddWithValue("@puntaje", puntaje);

                cn.Open();
                cmd.ExecuteNonQuery();
            }

            // Opcional: limpiar campos del modal
            txtNombrePublico.Text = string.Empty;
            txtTextoResena.Text = string.Empty;
            ddlPuntaje.ClearSelection();

            ClientScript.RegisterStartupScript(this.GetType(), "ok",
                "alert('¡Gracias por tu reseña!');", true);

            // Recargar lista de reseñas
            CargarResenas();
        }

        protected string RenderStars(object value)
        {
            int n = Convert.ToInt32(value);
            string s = "";

            for (int i = 0; i < n; i++) s += "<i class='fa fa-star'></i>";
            for (int i = n; i < 5; i++) s += "<i class='fa fa-star-o'></i>";

            return s;
        }

        protected void btnContact_Click(object sender, EventArgs e)
        {
            string rut = Request.Form[txtRut.UniqueID] ?? txtRut.Text;
            string nombre = Request.Form[txtNombre.UniqueID] ?? txtNombre.Text;
            string problema = Request.Form[txtMotivo.UniqueID] ?? txtMotivo.Text;

            rut = (rut ?? "").Trim();
            nombre = (nombre ?? "").Trim();
            problema = (problema ?? "").Trim();

            // ❌ Validación general: NO debe tener guion ni DV (solo números)
            if (!System.Text.RegularExpressions.Regex.IsMatch(rut, @"^[0-9]+$"))
            {
                ClientScript.RegisterStartupScript(this.GetType(), "rutInvalido",
                    "alert('El RUT debe contener solo números (sin guion ni dígito verificador).');", true);
                return;
            }

            if (rut == "" || nombre == "" || problema == "")
            {
                ClientScript.RegisterStartupScript(this.GetType(), "faltan",
                    "alert('Completa RUT, nombre y tu mensaje.');", true);
                return;
            }

            string cs = ConfigurationManager.ConnectionStrings["MySqlConn"].ConnectionString;

            try
            {
                using (var cn = new MySqlConnection(cs))
                using (var cmd = new MySqlCommand(
                    "INSERT INTO contacto_soporte (rut, nombre, problema) VALUES (@rut, @nombre, @problema)", cn))
                {
                    cmd.Parameters.AddWithValue("@rut", rut);
                    cmd.Parameters.AddWithValue("@nombre", nombre);
                    cmd.Parameters.AddWithValue("@problema", problema);

                    cn.Open();
                    cmd.ExecuteNonQuery();
                }

                txtRut.Text = "";
                txtNombre.Text = "";
                txtMotivo.Text = "";

                ClientScript.RegisterStartupScript(this.GetType(), "ok",
                    "alert('Tu mensaje fue enviado correctamente.');", true);
            }
            catch
            {
                ClientScript.RegisterStartupScript(this.GetType(), "err",
                    "alert('No se pudo enviar tu mensaje. Intenta nuevamente.');", true);
            }
        }
    }
}
