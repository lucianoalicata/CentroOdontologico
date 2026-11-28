namespace Clinica.Api.Seguridad
{
    public static class Politicas
    {
        public const string SoloPersonal = nameof(SoloPersonal);
        public const string SoloOdontologo = nameof(SoloOdontologo);
        public const string SoloAdministrador = nameof(SoloAdministrador);

        // Ver la historia clínica: odontólogo o administrador (la secretaría no accede a datos clínicos)
        public const string ConsultaHistoriaClinica = nameof(ConsultaHistoriaClinica);
    }
}
