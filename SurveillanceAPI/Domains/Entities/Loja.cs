using SurveillanceAPI.Exceptions;

namespace SurveillanceAPI.Domains
{
    public class Loja
    {
        public Guid LojaId { get; private set; }
        public string RazaoSocial { get; private set; } = null!;
        public string Cnpj { get; private set; } = null!;
        public DateTime DataCriacao { get; private set; }
        public bool StatusLoja { get; private set; } = true;

        // Agrupamento por rede (texto livre, sem entidade própria), localização e meta de notas por mês.
        public string? Rede { get; private set; }
        public string? Cidade { get; private set; }
        public string? Uf { get; private set; }
        public int? MetaMensalNotas { get; private set; }

        // Código da loja no ERP (ex.: "L01"). Os JSONs de estoque e ERP usam este código;
        // por isso ele precisa ser único dentro das lojas do mesmo auditor. XMLs são vinculados por CNPJ.
        public string? CodigoErp { get; private set; }
        
        public Guid AuditorUsuarioId { get; private set; }
        public Guid GerenteUsuarioId { get; private set; }
        public Guid CriadoPorUsuarioId { get; private set; }

        public Usuario Auditor { get; private set; } = null!;
        public Usuario Gerente { get; private set; } = null!;
        public Usuario CriadoPorUsuario { get; private set; } = null!;
        
        private Loja() { }

        public Loja(
            string razaoSocial,
            string cnpj,
            Guid auditorUsuarioId,
            Guid gerenteUsuarioId,
            Guid criadoPorUsuarioId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(razaoSocial);
            ArgumentException.ThrowIfNullOrWhiteSpace(cnpj);

            if (razaoSocial.Trim().Length > 180)
                throw new DomainException("Razão social muito longa.");

            var cnpjLimpo = NormalizarCnpj(cnpj);
            
            if (!CnpjValido(cnpjLimpo))
                throw new DomainException("CNPJ inválido.");

            if (auditorUsuarioId == Guid.Empty)
                throw new DomainException("Auditor inválido.");

            if (gerenteUsuarioId == Guid.Empty)
                throw new DomainException("Gerente inválido.");

            if (criadoPorUsuarioId == Guid.Empty)
                throw new DomainException("Usuário criador inválido.");

            LojaId = Guid.NewGuid();
            RazaoSocial = razaoSocial.Trim();
            Cnpj = cnpjLimpo;
            AuditorUsuarioId = auditorUsuarioId;
            CriadoPorUsuarioId = criadoPorUsuarioId;
            GerenteUsuarioId = gerenteUsuarioId; 
            DataCriacao = DateTime.UtcNow;
        }

        public void TrocarAuditor(Guid novoAuditorUsuarioId)
        {
            if (novoAuditorUsuarioId == Guid.Empty)
                throw new DomainException("Auditor inválido.");

            AuditorUsuarioId = novoAuditorUsuarioId;
        }

        public void TrocarGerente(Guid novoGerenteUsuarioId)
        {
            if (novoGerenteUsuarioId == Guid.Empty)
                throw new DomainException("Gerente inválido.");
            
            GerenteUsuarioId = novoGerenteUsuarioId;
        }
        
        public void AlterarRazaoSocial(string razaoSocial)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(razaoSocial);

            if (razaoSocial.Trim().Length > 180)
                throw new DomainException("Razão social muito longa.");

            RazaoSocial = razaoSocial.Trim();
        }

        private static readonly HashSet<string> UfsValidas = new(StringComparer.Ordinal)
        {
            "AC","AL","AP","AM","BA","CE","DF","ES","GO","MA","MT","MS","MG","PA","PB","PR","PE","PI",
            "RJ","RN","RS","RO","RR","SC","SP","SE","TO"
        };

        public void DefinirMeta(int? metaMensalNotas)
        {
            if (metaMensalNotas is < 0 or > 1_000_000)
                throw new DomainException("Meta mensal inválida.");

            MetaMensalNotas = metaMensalNotas;
        }

        public void DefinirCodigoErp(string? codigo)
        {
            if (string.IsNullOrWhiteSpace(codigo))
            {
                CodigoErp = null;
                return;
            }

            var limpo = codigo.Trim().ToUpperInvariant();

            if (limpo.Length > 20)
                throw new DomainException("O código da loja no ERP excede 20 caracteres.");

            if (!limpo.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
                throw new DomainException("O código da loja no ERP só pode ter letras, números, hífen e sublinhado.");

            CodigoErp = limpo;
        }

        // Sem código cadastrado na loja, ou sem código no arquivo, não há o que conferir.
        public bool CodigoErpConfere(string? codigoNoArquivo)
        {
            if (CodigoErp is null || string.IsNullOrWhiteSpace(codigoNoArquivo))
                return true;

            return string.Equals(CodigoErp, codigoNoArquivo.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        public void DefinirLocalizacao(string? rede, string? cidade, string? uf)
        {
            var ufLimpa = LimparTexto(uf, 2, "UF")?.ToUpperInvariant();
            if (ufLimpa is not null && !UfsValidas.Contains(ufLimpa))
                throw new DomainException("UF inválida.");

            Rede = LimparTexto(rede, 100, "Rede");
            Cidade = LimparTexto(cidade, 100, "Cidade");
            Uf = ufLimpa;
        }

        private static string? LimparTexto(string? valor, int maximo, string campo)
        {
            if (string.IsNullOrWhiteSpace(valor)) return null;

            var limpo = valor.Trim();
            if (limpo.Length > maximo)
                throw new DomainException($"{campo} excede {maximo} caracteres.");

            return limpo;
        }

        public void Desativar() => StatusLoja = false;
        public void Ativar() => StatusLoja = true;

        public static string NormalizarCnpj(string cnpj) =>
            new string(cnpj.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        
        public static bool CnpjValido(string cnpj)
        {
            if (cnpj.Length != 14 || cnpj.Distinct().Count() == 1)
                return false;

            int[] pesos1 = { 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
            int[] pesos2 = { 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };

            var digito1 = CalcularDigito(cnpj[..12], pesos1);
            var digito2 = CalcularDigito(cnpj[..12] + digito1, pesos2);

            return cnpj[12] - '0' == digito1 && cnpj[13] - '0' == digito2;
        }

        private static int CalcularDigito(string texto, int[] pesos)
        {
            var soma = 0;
            for (var i = 0; i < pesos.Length; i++)
                soma += (texto[i] - '0') * pesos[i];

            var resto = soma % 11;
            return resto < 2 ? 0 : 11 - resto;
    
        }
    }
}
