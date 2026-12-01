using System;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Windows.Forms;

namespace SistemaFacturacion
{
    public partial class Form1 : Form
    {
        // Variable para ir sumando el dinero de la venta
        decimal totalFactura = 0;
        decimal subtotalFactura = 0;
        decimal impuestoFactura = 0;
        decimal descuentoFactura = 0;
        decimal porcentajeDescuento = 0;

        string conexionString = @"Server=localhost\SQLEXPRESS; Database=TiendaFacturacionDB; Trusted_Connection=True;";

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            ConfigurarTabla();

            dgvDetalle.AllowUserToAddRows = false;

            txtProducto.ReadOnly = true;
            txtPrecio.ReadOnly = true;

            CargarProductos();
        }

        private void CalcularTotales()
        {
            // Los precios de los productos ya incluyen IVA.
            decimal totalConIVA = 0;

            foreach (DataGridViewRow fila in dgvDetalle.Rows)
            {
                if (fila.IsNewRow)
                    continue;

                totalConIVA += Convert.ToDecimal(
                    fila.Cells["Subtotal"].Value);
            }

            // Determinar el porcentaje de descuento.
            if (totalConIVA >= 100)
            {
                porcentajeDescuento = 0.10m;
            }
            else if (totalConIVA >= 50)
            {
                porcentajeDescuento = 0.05m;
            }
            else
            {
                porcentajeDescuento = 0;
            }

            // Subtotal sin IVA.
            subtotalFactura = Math.Round(
                totalConIVA / 1.13m, 2,
                MidpointRounding.AwayFromZero);

            // Total final con el descuento aplicado.
            totalFactura = Math.Round(
                totalConIVA * (1 - porcentajeDescuento), 2,
                MidpointRounding.AwayFromZero);

            // Base imponible después del descuento.
            decimal subtotalConDescuento = Math.Round(
                totalFactura / 1.13m, 2,
                MidpointRounding.AwayFromZero);

            // Descuento sin IVA.
            descuentoFactura = subtotalFactura - subtotalConDescuento;

            // IVA correspondiente al importe descontado.
            impuestoFactura = totalFactura - subtotalConDescuento;

            lblTotal.Text =
                "Total a pagar: $" + totalFactura.ToString("N2");

            lblDescuento.Text =
            "Descuento: " + porcentajeDescuento.ToString("P0");
        }


        private void ConfigurarTabla()
        {
            dgvDetalle.Columns.Clear();

            dgvDetalle.Columns.Add("ID_Producto", "ID");
            dgvDetalle.Columns.Add("Producto", "Producto");
            dgvDetalle.Columns.Add("Precio", "Precio Unitario");
            dgvDetalle.Columns.Add("Cantidad", "Cantidad");
            dgvDetalle.Columns.Add("Subtotal", "Subtotal");

            // El usuario no necesita ver el identificador.
            dgvDetalle.Columns["ID_Producto"].Visible = false;

            dgvDetalle.AllowUserToAddRows = false;
            dgvDetalle.ReadOnly = true;
            dgvDetalle.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        }


        private void ProbarConexion()
        {
            try
            {
                using (SqlConnection conexion = new SqlConnection(conexionString))
                {
                    conexion.Open();

                    string consulta = "SELECT COUNT(*) FROM Productos";

                    using (SqlCommand comando = new SqlCommand(consulta, conexion))
                    {
                        int cantidad = Convert.ToInt32(comando.ExecuteScalar());

                        MessageBox.Show(
                            $"Conexión exitosa.\nProductos registrados: {cantidad}"
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error de conexión: " + ex.Message);
            }
        }

        private void CargarProductos()
        {
            try
            {
                using (SqlConnection conexion = new SqlConnection(conexionString))
                {
                    conexion.Open();

                    string consulta = @"
                    SELECT ID_Producto, Nombre, Precio, Stock
                    FROM Productos
                    WHERE Activo = 1";

                    SqlDataAdapter adaptador = new SqlDataAdapter(consulta, conexion);

                    DataTable tabla = new DataTable();

                    adaptador.Fill(tabla);

                    cboProductos.DataSource = tabla;
                    cboProductos.DisplayMember = "Nombre";
                    cboProductos.ValueMember = "ID_Producto";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar los productos: " + ex.Message);
            }
        }

        // Se ejecuta al presionar "Agregar Producto"

        private void btnAgregar_Click(object sender, EventArgs e)
        {
            if (!(cboProductos.SelectedItem is DataRowView producto))
            {
                MessageBox.Show("Seleccione un producto.");
                return;
            }

            int idProducto = Convert.ToInt32(producto["ID_Producto"]);
            string nombre = producto["Nombre"].ToString();
            decimal precio = Convert.ToDecimal(producto["Precio"]);
            int stockDisponible = Convert.ToInt32(producto["Stock"]);

            if (!int.TryParse(txtCantidad.Text, out int cantidad)
                || cantidad <= 0)
            {
                MessageBox.Show("Ingrese una cantidad válida mayor que cero.");
                return;
            }

            // Contar las unidades que ya están en el carrito.
            int cantidadEnCarrito = 0;

            foreach (DataGridViewRow fila in dgvDetalle.Rows)
            {
                if (fila.IsNewRow)
                    continue;

                int idEnCarrito = Convert.ToInt32(
                    fila.Cells["ID_Producto"].Value);

                if (idEnCarrito == idProducto)
                {
                    cantidadEnCarrito += Convert.ToInt32(
                        fila.Cells["Cantidad"].Value);
                }
            }

            // Validar las existencias antes de agregar.
            if (cantidad > stockDisponible - cantidadEnCarrito)
            {
                MessageBox.Show(
                    "No hay suficientes existencias.\n" +
                    "Stock disponible: " + stockDisponible + "\n" +
                    "Unidades en el carrito: " + cantidadEnCarrito,
                    "Stock insuficiente",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            // Agregar únicamente si hay suficiente stock.
            decimal subtotal = precio * cantidad;

            dgvDetalle.Rows.Add(
                idProducto,
                nombre,
                precio,
                cantidad,
                subtotal
            );

            CalcularTotales();
            txtCantidad.Clear();
            txtCantidad.Focus();
        }


        // Se ejecuta al presionar "Generar Factura"

        private void btnFacturar_Click(object sender, EventArgs e)
        {
            if (dgvDetalle.Rows.Count == 0)
            {
                MessageBox.Show("No hay productos en la factura.");
                return;
            }

            using (SqlConnection conexion = new SqlConnection(conexionString))
            {
                try
                {
                    conexion.Open();

                    using (SqlTransaction transaccion = conexion.BeginTransaction())
                    {
                        try
                        {
                            // 1. Registrar la venta.
                            string sqlVenta = @"
                        INSERT INTO Ventas
                            (Fecha, Subtotal, Impuesto, Descuento, Total)
                        OUTPUT INSERTED.ID_Venta
                        VALUES
                            (GETDATE(), @Subtotal, @Impuesto, @Descuento, @Total)";

                            int idVenta;

                            using (SqlCommand comando = new SqlCommand(
                                sqlVenta, conexion, transaccion))
                            {
                                comando.Parameters.AddWithValue(
                                    "@Subtotal", subtotalFactura);

                                comando.Parameters.AddWithValue(
                                    "@Impuesto", impuestoFactura);

                                comando.Parameters.AddWithValue(
                                    "@Descuento", descuentoFactura);

                                comando.Parameters.AddWithValue(
                                    "@Total", totalFactura);


                                idVenta = Convert.ToInt32(comando.ExecuteScalar());

                            }

                            // 2. Registrar cada producto vendido.
                            string sqlDetalle = @"
                        INSERT INTO DetalleVentas
                            (ID_Venta, ID_Producto, Cantidad,
                             PrecioUnitario, Subtotal)
                        VALUES
                            (@ID_Venta, @ID_Producto, @Cantidad,
                             @PrecioUnitario, @Subtotal)";

                            foreach (DataGridViewRow fila in dgvDetalle.Rows)
                            {
                                if (fila.IsNewRow)
                                    continue;

                                int idProducto = Convert.ToInt32(
                                    fila.Cells["ID_Producto"].Value);

                                int cantidad = Convert.ToInt32(
                                    fila.Cells["Cantidad"].Value);

                                decimal precio = Convert.ToDecimal(
                                    fila.Cells["Precio"].Value);

                                decimal subtotal = Convert.ToDecimal(
                                    fila.Cells["Subtotal"].Value);

                                using (SqlCommand comandoDetalle =
                                    new SqlCommand(sqlDetalle, conexion, transaccion))
                                {
                                    comandoDetalle.Parameters.AddWithValue(
                                        "@ID_Venta", idVenta);

                                    comandoDetalle.Parameters.AddWithValue(
                                        "@ID_Producto", idProducto);

                                    comandoDetalle.Parameters.AddWithValue(
                                        "@Cantidad", cantidad);

                                    comandoDetalle.Parameters.AddWithValue(
                                        "@PrecioUnitario", precio);

                                    comandoDetalle.Parameters.AddWithValue(
                                        "@Subtotal", subtotal);

                                    comandoDetalle.ExecuteNonQuery();
                                }


                                // Descontamos las unidades vendidas.
                                string sqlStock = @"
                                UPDATE Productos
                                SET Stock = Stock - @Cantidad
                                WHERE ID_Producto = @ID_Producto
                                  AND Activo = 1
                                  AND Stock >= @Cantidad";

                                using (SqlCommand comandoStock =
                                    new SqlCommand(sqlStock, conexion, transaccion))
                                {
                                    comandoStock.Parameters.AddWithValue(
                                        "@Cantidad", cantidad);

                                    comandoStock.Parameters.AddWithValue(
                                        "@ID_Producto", idProducto);

                                    int filasActualizadas =
                                        comandoStock.ExecuteNonQuery();

                                    if (filasActualizadas != 1)
                                    {
                                        throw new Exception(
                                            "Stock insuficiente para el producto: " +
                                            fila.Cells["Producto"].Value);
                                    }
                                }

                            }

                            // 3. Confirmar todos los cambios.
                            transaccion.Commit();
                        }
                        catch
                        {
                            // Si algo falla, cancelar toda la venta.
                            transaccion.Rollback();
                            throw;
                        }
                    }

                    MessageBox.Show("¡Venta registrada correctamente!");

                    MostrarFactura();

                    dgvDetalle.Rows.Clear();
                    CalcularTotales();
                    CargarProductos();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "Error al registrar la venta: " + ex.Message);
                }
            }
        }

        private void cboProductos_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cboProductos.SelectedItem is DataRowView producto)
            {
                txtProducto.Text = producto["Nombre"].ToString();

                decimal precio = Convert.ToDecimal(producto["Precio"]);

                txtPrecio.Text = precio.ToString("0.00");
            }
        }

        private void MostrarFactura()
        {
            StringBuilder factura = new StringBuilder();

            factura.AppendLine("TIENDA - COMPROBANTE DE VENTA");
            factura.AppendLine("------------------------------");

            factura.AppendLine("Fecha: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"));

            factura.AppendLine("------------------------------");

            foreach (DataGridViewRow fila in dgvDetalle.Rows)
            {
                if (fila.IsNewRow)
                    continue;

                string nombre = fila.Cells["Producto"].Value.ToString() ?? "";

                decimal precio = Convert.ToDecimal(fila.Cells["Precio"].Value);

                int cantidad = Convert.ToInt32(fila.Cells["Cantidad"].Value);

                decimal subtotal = Convert.ToDecimal(fila.Cells["Subtotal"].Value);

                factura.AppendLine("Producto: " + nombre);
                factura.AppendLine("Precio: $" + precio.ToString("N2"));
                factura.AppendLine("Cantidad: " + cantidad);
                factura.AppendLine("Subtotal: $" + subtotal.ToString("N2"));

                factura.AppendLine("------------------------------");
            }


            factura.AppendLine(
            "Subtotal sin IVA: $" + subtotalFactura.ToString("N2"));

            factura.AppendLine(
                "Descuento (" + porcentajeDescuento.ToString("P0") +
                "): -$" + descuentoFactura.ToString("N2"));

            factura.AppendLine(
                "Subtotal con descuento: $" +
                (subtotalFactura - descuentoFactura).ToString("N2"));

            factura.AppendLine(
                "IVA (13%): $" + impuestoFactura.ToString("N2"));

            factura.AppendLine("------------------------------");

            factura.AppendLine(
                "TOTAL: $" + totalFactura.ToString("N2"));


            factura.AppendLine("------------------------------");
            factura.AppendLine("Gracias por su compra.");

            MessageBox.Show(factura.ToString(), "Comprobante de venta");
        }

        private void btnEliminar_Click(object sender, EventArgs e)
        {
            if (dgvDetalle.SelectedRows.Count == 0)
            {
                MessageBox.Show(
                    "Seleccione un producto para eliminar.");
                return;
            }

            // Obtenemos la fila seleccionada.
            DataGridViewRow filaSeleccionada =
                dgvDetalle.SelectedRows[0];

            // Confirmamos que el usuario quiera eliminarla.
            DialogResult respuesta = MessageBox.Show(
                "¿Desea quitar este producto de la factura?",
                "Confirmar eliminación",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (respuesta == DialogResult.Yes)
            {
                // Quitamos el producto del carrito.
                dgvDetalle.Rows.Remove(filaSeleccionada);

                // Recalculamos subtotal, IVA y total.
                CalcularTotales();
            }
        }

        private void btnAutores_Click(object sender, EventArgs e)
        {
            using (frmAutores autores = new frmAutores())
            {
                autores.ShowDialog(this);
            }
        }

        private void btnAdministrarProductos_Click(object sender, EventArgs e)
        {
            using (FrmProductos ventana = new FrmProductos())
            {
                ventana.ShowDialog(this);
            }

            CargarProductos();
        }
    }
}
