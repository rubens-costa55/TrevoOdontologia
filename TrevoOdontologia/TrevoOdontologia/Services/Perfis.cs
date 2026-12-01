using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using TrevoOdontologia.Data;

namespace TrevoOdontologia
{
    /// <summary>Perfis de acesso e os módulos que cada um pode abrir.</summary>
    public static class Perfis
    {
        public const string Administrador = "Administrador";
        public const string Dentista = "Dentista";
        public const string Recepcao = "Recepção";
        public const string Financeiro = "Financeiro";
        public const string Auxiliar = "Auxiliar";

        public static readonly string[] Todos =
            { Administrador, Dentista, Recepcao, Financeiro, Auxiliar };

        /// <summary>Módulos do menu lateral, na ordem em que aparecem.</summary>
        public static readonly string[] Modulos =
        {
            "Dashboard", "Agendamentos", "Pacientes", "Prontuários",
            "Odontograma", "Tratamentos", "Profissionais", "Financeiro", "Estoque",
            "Documentos", "Comunicação", "Relatórios", "Configurações"
        };

        public static IEnumerable<string> ModulosPadrao(string perfil) => perfil switch
        {
            Administrador => Modulos,
            Dentista => new[] { "Dashboard", "Agendamentos", "Pacientes", "Prontuários", "Odontograma", "Tratamentos", "Documentos", "Comunicação" },
            Recepcao => new[] { "Dashboard", "Agendamentos", "Pacientes", "Documentos", "Comunicação", "Estoque" },
            Financeiro => new[] { "Dashboard", "Pacientes", "Financeiro", "Relatórios" },
            Auxiliar => new[] { "Dashboard", "Agendamentos", "Pacientes", "Odontograma", "Estoque" },
            _ => new[] { "Dashboard" }
        };

        private static HashSet<string>? cache;

        /// <summary>Verifica se o usuário logado pode abrir o módulo.</summary>
        public static bool Pode(string modulo)
        {
            var usuario = Services.Sessao.Usuario;
            if (usuario == null) return false;
            if (usuario.Perfil == Administrador) return true;
            if (modulo == "Dashboard") return true;

            cache ??= Db.Tabela("SELECT Modulo FROM PerfilPermissoes WHERE Perfil = $p;", "$p", usuario.Perfil)
                .AsEnumerable()
                .Select(r => r.Field<string>("Modulo")!)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            return cache.Contains(modulo);
        }

        public static void LimparCache() => cache = null;
    }
}
