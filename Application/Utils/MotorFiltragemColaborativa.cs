using Domain.Dtos.Recomendacao.Respost;

namespace Application.Utils;

/// <summary>
/// Filtragem colaborativa sobre a matriz usuário × jogo (pesos implícitos de <see cref="PesoInteracaoUtil"/>).
///
/// - Item-item: dois jogos são parecidos quando as MESMAS pessoas reagem do mesmo jeito a eles
///   (cosseno entre colunas, com encolhimento para pares com pouca gente em comum).
/// - Usuário-usuário: compatibilidade entre jogadores combina concordância nos jogos em comum,
///   confiança (quantos jogos em comum) e sobreposição das bibliotecas.
/// </summary>
public sealed class MotorFiltragemColaborativa
{
    /// <summary>Encolhimento: com n usuários em comum a similaridade é multiplicada por n / (n + λ).</summary>
    public const double LambdaEncolhimentoItem = 3.0;

    /// <summary>Escala da confiança 1 - e^(-n/k): 1 jogo em comum ≈ 28%, 3 ≈ 63%, 6 ≈ 86%, 10 ≈ 96%.</summary>
    public const double EscalaConfiancaJogosEmComum = 3.0;

    /// <summary>Limite de jogos por usuário considerados na co-ocorrência (evita custo quadrático com bibliotecas enormes).</summary>
    public const int MaximoJogosPorUsuarioNaCoocorrencia = 250;

    private readonly Dictionary<int, Dictionary<int, double>> _pesosPorUsuario = [];
    private readonly Dictionary<int, Dictionary<int, double>> _pesosPorJogo = [];
    private readonly Dictionary<int, double> _normaPorJogo = [];

    public MotorFiltragemColaborativa(IEnumerable<InteracaoUsuarioJogoRespostDto> interacoes)
    {
        foreach (var grupoUsuario in interacoes.GroupBy(i => i.IdUsuario))
        {
            var lista = grupoUsuario.ToList();
            var mediaNotas = PesoInteracaoUtil.CalcularMediaNotas(lista);
            var pesos = new Dictionary<int, double>();

            foreach (
                var interacao in lista
                    .OrderByDescending(i => i.DataAtualizacao)
                    .Take(MaximoJogosPorUsuarioNaCoocorrencia)
            )
            {
                var peso = PesoInteracaoUtil.Calcular(interacao, mediaNotas);
                if (Math.Abs(peso) < 0.01)
                {
                    continue;
                }

                pesos[interacao.IdJogo] = peso;
            }

            if (pesos.Count == 0)
            {
                continue;
            }

            _pesosPorUsuario[grupoUsuario.Key] = pesos;
            foreach (var (idJogo, peso) in pesos)
            {
                if (!_pesosPorJogo.TryGetValue(idJogo, out var coluna))
                {
                    coluna = [];
                    _pesosPorJogo[idJogo] = coluna;
                }

                coluna[grupoUsuario.Key] = peso;
            }
        }

        foreach (var (idJogo, coluna) in _pesosPorJogo)
        {
            _normaPorJogo[idJogo] = Math.Sqrt(coluna.Values.Sum(p => p * p));
        }
    }

    public int TotalUsuarios => _pesosPorUsuario.Count;

    public IReadOnlyDictionary<int, double> ObterPesosUsuario(int idUsuario)
    {
        return _pesosPorUsuario.TryGetValue(idUsuario, out var pesos)
            ? pesos
            : new Dictionary<int, double>();
    }

    public record JogoSimilar(int IdJogo, double Similaridade, int UsuariosEmComum);

    /// <summary>"Quem jogou X também jogou": similaridade de cosseno item-item com encolhimento.</summary>
    public IReadOnlyList<JogoSimilar> ObterJogosSimilares(int idJogo, int limite)
    {
        if (!_pesosPorJogo.TryGetValue(idJogo, out var colunaBase) || _normaPorJogo[idJogo] <= 0)
        {
            return [];
        }

        var produto = new Dictionary<int, double>();
        var emComum = new Dictionary<int, int>();

        foreach (var (idUsuario, pesoBase) in colunaBase)
        {
            foreach (var (outroJogo, pesoOutro) in _pesosPorUsuario[idUsuario])
            {
                if (outroJogo == idJogo)
                {
                    continue;
                }

                produto[outroJogo] = produto.GetValueOrDefault(outroJogo) + (pesoBase * pesoOutro);
                emComum[outroJogo] = emComum.GetValueOrDefault(outroJogo) + 1;
            }
        }

        var normaBase = _normaPorJogo[idJogo];

        return produto
            .Select(kv =>
            {
                var normaOutro = _normaPorJogo[kv.Key];
                var cosseno = normaOutro > 0 ? kv.Value / (normaBase * normaOutro) : 0.0;
                var n = emComum[kv.Key];
                var encolhido = cosseno * (n / (n + LambdaEncolhimentoItem));
                return new JogoSimilar(kv.Key, encolhido, n);
            })
            .Where(s => s.Similaridade > 0.0)
            .OrderByDescending(s => s.Similaridade)
            .ThenByDescending(s => s.UsuariosEmComum)
            .ThenBy(s => s.IdJogo)
            .Take(limite)
            .ToList();
    }

    public record JogoRecomendado(int IdJogo, double Pontuacao, int IdJogoMotivo);

    /// <summary>
    /// Recomendações para um usuário: para cada jogo que ele curtiu, soma a similaridade dos vizinhos ponderada
    /// pelo quanto ele curtiu. O jogo que mais contribuiu vira o motivo ("Porque você curtiu X").
    /// </summary>
    public IReadOnlyList<JogoRecomendado> RecomendarParaUsuario(
        IReadOnlyDictionary<int, double> pesosUsuario,
        int limite,
        int vizinhosPorJogo = 40
    )
    {
        var jaConhecidos = pesosUsuario.Keys.ToHashSet();
        var pontuacoes = new Dictionary<int, double>();
        var melhorContribuicao = new Dictionary<int, (int IdJogoMotivo, double Valor)>();

        foreach (var (idJogoCurtido, pesoUsuario) in pesosUsuario.Where(p => p.Value > 0))
        {
            foreach (var similar in ObterJogosSimilares(idJogoCurtido, vizinhosPorJogo))
            {
                if (jaConhecidos.Contains(similar.IdJogo))
                {
                    continue;
                }

                var contribuicao = similar.Similaridade * pesoUsuario;
                pontuacoes[similar.IdJogo] =
                    pontuacoes.GetValueOrDefault(similar.IdJogo) + contribuicao;

                if (
                    !melhorContribuicao.TryGetValue(similar.IdJogo, out var atual)
                    || contribuicao > atual.Valor
                )
                {
                    melhorContribuicao[similar.IdJogo] = (idJogoCurtido, contribuicao);
                }
            }
        }

        return pontuacoes
            .Where(kv => kv.Value > 0)
            .OrderByDescending(kv => kv.Value)
            .ThenBy(kv => kv.Key)
            .Take(limite)
            .Select(kv => new JogoRecomendado(
                kv.Key,
                kv.Value,
                melhorContribuicao[kv.Key].IdJogoMotivo
            ))
            .ToList();
    }

    public record ResultadoCompatibilidade(
        int IdUsuario,
        int Percentual,
        IReadOnlyList<int> IdsJogosEmComum,
        int TotalJogosEmComum
    );

    /// <summary>
    /// Compatibilidade de gosto entre dois jogadores (0 a 100).
    /// 85% vem da concordância nos jogos em comum (cosseno dos pesos, mapeado para 0-1) multiplicada pela confiança
    /// 1 - e^(-n/3); 15% vem da sobreposição das bibliotecas (Jaccard). Duas pessoas com 1 jogo em comum nunca
    /// aparecem como "almas gêmeas".
    /// </summary>
    public static ResultadoCompatibilidade CalcularCompatibilidade(
        int idOutroUsuario,
        IReadOnlyDictionary<int, double> pesosA,
        IReadOnlyDictionary<int, double> pesosB
    )
    {
        var emComum = pesosA.Keys.Where(pesosB.ContainsKey).ToList();
        if (emComum.Count == 0)
        {
            return new ResultadoCompatibilidade(idOutroUsuario, 0, [], 0);
        }

        double produto = 0.0,
            normaA = 0.0,
            normaB = 0.0;
        foreach (var idJogo in emComum)
        {
            var a = pesosA[idJogo];
            var b = pesosB[idJogo];
            produto += a * b;
            normaA += a * a;
            normaB += b * b;
        }

        var cosseno = normaA > 0 && normaB > 0 ? produto / Math.Sqrt(normaA * normaB) : 0.0;
        var concordancia = (cosseno + 1.0) / 2.0;
        var confianca = 1.0 - Math.Exp(-emComum.Count / EscalaConfiancaJogosEmComum);
        var uniao = pesosA.Count + pesosB.Count - emComum.Count;
        var jaccard = uniao > 0 ? (double)emComum.Count / uniao : 0.0;
        var sobreposicao = Math.Min(1.0, jaccard * 2.0);

        var percentual = (int)
            Math.Round(((concordancia * confianca * 0.85) + (sobreposicao * 0.15)) * 100.0);

        var jogosOrdenados = emComum
            .Where(id => pesosA[id] > 0 && pesosB[id] > 0)
            .OrderByDescending(id => pesosA[id] + pesosB[id])
            .Concat(emComum.Where(id => pesosA[id] <= 0 || pesosB[id] <= 0))
            .ToList();

        return new ResultadoCompatibilidade(
            idOutroUsuario,
            Math.Clamp(percentual, 0, 100),
            jogosOrdenados,
            emComum.Count
        );
    }

    /// <summary>Jogadores com gosto parecido: só avalia quem tem pelo menos um jogo em comum (índice invertido).</summary>
    public IReadOnlyList<ResultadoCompatibilidade> ObterUsuariosCompativeis(
        int idUsuario,
        IReadOnlyDictionary<int, double> pesosUsuario,
        IReadOnlySet<int> idsIgnorados,
        int limite,
        int percentualMinimo
    )
    {
        var candidatos = new HashSet<int>();
        foreach (var idJogo in pesosUsuario.Keys)
        {
            if (_pesosPorJogo.TryGetValue(idJogo, out var coluna))
            {
                candidatos.UnionWith(coluna.Keys);
            }
        }

        candidatos.Remove(idUsuario);
        candidatos.ExceptWith(idsIgnorados);

        return candidatos
            .Select(id => CalcularCompatibilidade(id, pesosUsuario, _pesosPorUsuario[id]))
            .Where(r => r.Percentual >= percentualMinimo)
            .OrderByDescending(r => r.Percentual)
            .ThenByDescending(r => r.TotalJogosEmComum)
            .ThenBy(r => r.IdUsuario)
            .Take(limite)
            .ToList();
    }
}
