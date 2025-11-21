<%@ Page Title="SOPORTE - SOLICITUDES" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Soporte.aspx.cs" Inherits="bluesky.Admin.Soporte" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">



    <div class="card">

        <div class="mb-3 col-md-12">
            <div class="table-responsive text-nowrap">
                <asp:GridView ID="gvCustomers" runat="server" AutoGenerateColumns="false" CssClass="table table-bordered" Style="width: 100%; background-color: aliceblue;" OnRowDataBound="gvCustomers_RowDataBound"
                    ClientIDMode="Static" Font-Size="11px" HeaderStyle-Font-Size="12px">
                    <Columns>
                        <asp:BoundField DataField="id" HeaderText="ID" />
                        <asp:BoundField DataField="rut" HeaderText="RUT" />
                        <asp:BoundField DataField="nombre" HeaderText="NOMBRE" />
                        <asp:BoundField DataField="problema" HeaderText="PROBLEMA" />
                    </Columns>
                </asp:GridView>
            </div>
        </div>

        <div class="card-footer text-muted text-center small">
            Mostrando datos de alumnos registrados en el sistema BlueSky Financial.
        </div>
    </div>


</asp:Content>


