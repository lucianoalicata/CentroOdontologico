namespace Clinica.Api.Seguridad
{
    public static class Politicas
    {
        public const string SoloPersonal = nameof(SoloPersonal);
        public const string SoloOdontologo = nameof(SoloOdontologo);
        public const string SoloAdministrador = nameof(SoloAdministrador);

        // Ver la historia clínica: odontólogo o administrador (la secretaría no accede a datos clínicos)
        public const string ConsultaHistoriaClinica = nameof(ConsultaHistoriaClinica);

        // Cobros: pagos, cuotas, anulaciones y presentaciones a obras sociales (secretaría o administrador)
        public const string GestionCobros = nameof(GestionCobros);

        // Portal del paciente: cada operación actúa sobre el perfil de la sesión
        public const string SoloPaciente = nameof(SoloPaciente);
    }
}
