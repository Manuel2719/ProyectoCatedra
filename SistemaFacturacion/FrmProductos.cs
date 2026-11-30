using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace SistemaFacturacion
{
    public partial class FrmProductos : Form
    {
        private readonly string conexionString =
            @"Server=localhost\SQLEXPRESS;Database=TiendaFacturacionDB;Trusted_Connection=True;";

        private int idSeleccionado = 0;
        private bool productoActivo = true;

        public FrmProductos()
        {
            InitializeComponent();

            // Vincular eventos
            Load += FrmProductos_Load;
            btnAgregar.Click += BtnAgregar_Click;
            btnActualizar.Click += BtnActualizar_Click;
            btnEstado.Click += BtnDesactivar_Click;
            btnLimpiar.Click += BtnLimpiar_Click;
            txtBuscar.TextChanged += TxtBuscar_TextChanged;
            dgvProductos.CellClick += DgvProductos_CellClick;
        }

        private void FrmProductos_Load(object sender, EventArgs e)
        {
            CargarCategorias();
            CargarProductos();
            LimpiarCampos();
        }

        private void TxtBuscar_TextChanged(object sender, EventArgs e)
        {
            CargarProductos();
            LimpiarCampos();
        }

        private void CargarCategorias()
        {
            try
            {
                using (SqlConnection conexion =
                    new SqlConnection(conexionString))
                {
                    SqlDataAdapter adaptador = new SqlDataAdapter(
                        "SELECT ID_Categoria, Nombre FROM Categorias ORDER BY Nombre",
                        conexion);

                    DataTable tabla = new DataTable();
                    adaptador.Fill(tabla);

                    cboCategoria.DataSource = tabla;
                    cboCategoria.DisplayMember = "Nombre";
                    cboCategoria.ValueMember = "ID_Categoria";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar categorías: " + ex.Message);
            }
        }

        private void CargarProductos()
        {
            try
            {
                using (SqlConnection conexion =
                    new SqlConnection(conexionString))
                {
                    string consulta = @"
                        SELECT
                            p.ID_Producto,
                            p.Codigo,
                            p.Nombre,
                            p.Precio,
                            p.Stock,
                            p.ID_Categoria,
                            c.Nombre AS Categoria,
                            p.Activo
                        FROM Productos p
                        LEFT JOIN Categorias c
                            ON p.ID_Categoria = c.ID_Categoria
                        WHERE p.Codigo LIKE @Buscar
                           OR p.Nombre LIKE @Buscar
                        ORDER BY p.ID_Producto DESC";

                    using (SqlCommand comando =
                        new SqlCommand(consulta, conexion))
                    {
                        comando.Parameters.AddWithValue(
                            "@Buscar", "%" + txtBuscar.Text.Trim() + "%");

                        SqlDataAdapter adaptador =
                            new SqlDataAdapter(comando);

                        DataTable tabla = new DataTable();
                        adaptador.Fill(tabla);

                        dgvProductos.DataSource = tabla;

                        dgvProductos.Columns["ID_Producto"].Visible = false;
                        dgvProductos.Columns["ID_Categoria"].Visible = false;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar productos: " + ex.Message);
            }
        }

        private bool ValidarCampos()
        {
            if (string.IsNullOrWhiteSpace(txtCodigo.Text) ||
                string.IsNullOrWhiteSpace(txtNombre.Text))
            {
                MessageBox.Show("Ingrese código y nombre.");
                return false;
            }

            if (!decimal.TryParse(txtPrecio.Text, out decimal precio) ||
                precio <= 0)
            {
                MessageBox.Show("Ingrese un precio válido mayor que cero.");
                return false;
            }

            if (cboCategoria.SelectedValue == null ||
                cboCategoria.SelectedValue is DataRowView)
            {
                MessageBox.Show("Seleccione una categoría.");
                return false;
            }

            return true;
        }

        private void BtnAgregar_Click(object sender, EventArgs e)
        {
            if (!ValidarCampos()) return;

            try
            {
                using (SqlConnection conexion =
                    new SqlConnection(conexionString))
                {
                    string consulta = @"
                        INSERT INTO Productos
                            (Codigo, Nombre, Precio, Stock, Activo, ID_Categoria)
                        VALUES
                            (@Codigo, @Nombre, @Precio, @Stock, 1, @Categoria)";

                    using (SqlCommand comando =
                        new SqlCommand(consulta, conexion))
                    {
                        AgregarParametros(comando);
                        conexion.Open();
                        comando.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Producto agregado correctamente.");
                CargarProductos();
                LimpiarCampos();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al agregar: " + ex.Message);
            }
        }

        private void BtnActualizar_Click(object sender, EventArgs e)
        {
            if (idSeleccionado == 0)
            {
                MessageBox.Show("Seleccione un producto de la tabla.");
                return;
            }

            if (!ValidarCampos()) return;

            try
            {
                using (SqlConnection conexion =
                    new SqlConnection(conexionString))
                {
                    string consulta = @"
                        UPDATE Productos
                        SET Codigo = @Codigo,
                            Nombre = @Nombre,
                            Precio = @Precio,
                            Stock = @Stock,
                            ID_Categoria = @Categoria
                        WHERE ID_Producto = @ID";

                    using (SqlCommand comando =
                        new SqlCommand(consulta, conexion))
                    {
                        AgregarParametros(comando);

                        comando.Parameters.Add("@ID", SqlDbType.Int)
                            .Value = idSeleccionado;

                        conexion.Open();
                        comando.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Producto actualizado.");
                CargarProductos();
                LimpiarCampos();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al actualizar: " + ex.Message);
            }
        }

        private void BtnDesactivar_Click(object sender, EventArgs e)
        {
            if (idSeleccionado == 0)
            {
                MessageBox.Show("Seleccione un producto.");
                return;
            }

            string accion = productoActivo ? "desactivar" : "reactivar";

            DialogResult respuesta = MessageBox.Show(
                $"¿Desea {accion} este producto?",
                "Confirmar",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (respuesta != DialogResult.Yes)
                return;

            try
            {
                using (SqlConnection conexion =
                    new SqlConnection(conexionString))
                using (SqlCommand comando = new SqlCommand(
                    @"UPDATE Productos
                      SET Activo = @Activo
                      WHERE ID_Producto = @ID", conexion))
                {
                    comando.Parameters.Add("@Activo", SqlDbType.Bit)
                        .Value = !productoActivo;

                    comando.Parameters.Add("@ID", SqlDbType.Int)
                        .Value = idSeleccionado;

                    conexion.Open();

                    int filas = comando.ExecuteNonQuery();

                    if (filas == 0)
                    {
                        MessageBox.Show("No se encontró el producto.");
                        return;
                    }
                }

                MessageBox.Show(
                    productoActivo
                        ? "Producto desactivado correctamente."
                        : "Producto reactivado correctamente.");

                CargarProductos();
                LimpiarCampos();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error al cambiar el estado: " + ex.Message);
            }
        }

        private void AgregarParametros(SqlCommand comando)
        {
            comando.Parameters.Add("@Codigo", SqlDbType.VarChar, 20)
                .Value = txtCodigo.Text.Trim();

            comando.Parameters.Add("@Nombre", SqlDbType.VarChar, 100)
                .Value = txtNombre.Text.Trim();

            SqlParameter parametroPrecio =
                comando.Parameters.Add("@Precio", SqlDbType.Decimal);

            parametroPrecio.Precision = 10;
            parametroPrecio.Scale = 2;
            parametroPrecio.Value = decimal.Parse(txtPrecio.Text);

            comando.Parameters.Add("@Stock", SqlDbType.Int)
                .Value = Convert.ToInt32(nudStock.Value);

            comando.Parameters.Add("@Categoria", SqlDbType.Int)
                .Value = Convert.ToInt32(cboCategoria.SelectedValue);
        }

        private void DgvProductos_CellClick(
            object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            DataGridViewRow fila = dgvProductos.Rows[e.RowIndex];

            idSeleccionado = Convert.ToInt32(
                fila.Cells["ID_Producto"].Value);

            txtCodigo.Text = Convert.ToString(
                fila.Cells["Codigo"].Value);

            txtNombre.Text = Convert.ToString(
                fila.Cells["Nombre"].Value);

            txtPrecio.Text = Convert.ToDecimal(
                fila.Cells["Precio"].Value).ToString("0.00");

            nudStock.Value = Convert.ToDecimal(
                fila.Cells["Stock"].Value);

            object categoria = fila.Cells["ID_Categoria"].Value;

            if (categoria != DBNull.Value)
                cboCategoria.SelectedValue = Convert.ToInt32(categoria);
            else
                cboCategoria.SelectedIndex = -1;

            productoActivo = Convert.ToBoolean(
                fila.Cells["Activo"].Value);

            btnEstado.Text = productoActivo
                ? "Desactivar"
                : "Reactivar";

            btnEstado.BackColor = productoActivo
                ? Color.IndianRed
                : Color.SeaGreen;
        }

        private void BtnLimpiar_Click(object sender, EventArgs e)
        {
            LimpiarCampos();
        }

        private void LimpiarCampos()
        {
            idSeleccionado = 0;
            txtCodigo.Clear();
            txtNombre.Clear();
            txtPrecio.Clear();
            nudStock.Value = 0;
            cboCategoria.SelectedIndex = -1;
            dgvProductos.ClearSelection();

            productoActivo = true;
            btnEstado.Text = "Desactivar";
            btnEstado.BackColor = Color.IndianRed;
        }
    }
}