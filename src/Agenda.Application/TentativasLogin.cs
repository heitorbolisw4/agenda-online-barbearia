namespace Agenda.Application;

// Bloqueio por senha errada, contado por IP.
// 5 falhas seguidas => o IP fica bloqueado por 5 minutos, e aí até a senha CERTA é recusada.
// Login certo fora do bloqueio zera a contagem. A contagem também zera 5 minutos depois da última falha.
// Fica em memória: reiniciar a API zera tudo. Serve para uma instância só (o nosso caso).
public sealed class TentativasLogin(TimeProvider relogio)
{
    public const int MaxFalhas = 5;
    public static readonly TimeSpan TempoBloqueio = TimeSpan.FromMinutes(5);

    // Teto de IPs guardados; passou disso, joga fora os registros vencidos.
    private const int MaxRegistros = 10_000;

    private sealed class Registro
    {
        public int Falhas;
        public DateTimeOffset UltimaFalha;
    }

    private readonly Dictionary<string, Registro> _registros = new();
    private readonly Lock _trava = new();

    public bool EstaBloqueado(string ip)
    {
        lock (_trava)
        {
            if (!_registros.TryGetValue(ip, out var registro)) return false;
            if (Venceu(registro))
            {
                _registros.Remove(ip);
                return false;
            }
            return registro.Falhas >= MaxFalhas;
        }
    }

    public void RegistrarFalha(string ip)
    {
        lock (_trava)
        {
            if (!_registros.TryGetValue(ip, out var registro) || Venceu(registro))
            {
                registro = new Registro();
                _registros[ip] = registro;
            }
            registro.Falhas++;
            registro.UltimaFalha = relogio.GetUtcNow();

            if (_registros.Count > MaxRegistros) RemoverVencidos();
        }
    }

    public void RegistrarSucesso(string ip)
    {
        lock (_trava) _registros.Remove(ip);
    }

    private bool Venceu(Registro registro) => relogio.GetUtcNow() - registro.UltimaFalha >= TempoBloqueio;

    private void RemoverVencidos()
    {
        foreach (var ip in _registros.Where(par => Venceu(par.Value)).Select(par => par.Key).ToList())
        {
            _registros.Remove(ip);
        }
    }
}
