using Agenda.Application.Exceptions;
using Agenda.Application.Interface;
using Agenda.Domain;
using Agenda.Domain.Exceptions;

namespace Agenda.Application;


public class GestaoProfissionais(IProfissionalRepositorio profissionalRepositorio, IAuthService authService)
{
    public async Task<Profissional> Criar(string nome, string login, string senha)
    {
        if(string.IsNullOrWhiteSpace(senha) || senha.Length < 6)
        {
            throw new DomainException("A senha precisa de pelo menos 6 caracteres");
        }
        var loginExiste = await profissionalRepositorio.LoginExiste(login);
        if (loginExiste)
        {
            throw new ConflictException("Este login ja foi cadastrado");
        }
        var hashSenha = authService.Hash(senha);
        var profissional = Profissional.Criar(nome, login, hashSenha);
        profissionalRepositorio.Adicionar(profissional);
        // Segunda a sábado, 09:00 às 20:00.
        for (var dia = DayOfWeek.Monday; dia <= DayOfWeek.Saturday; dia++)
        {
            
            var inicio = new TimeOnly(9, 0);
            var fim = new TimeOnly(20, 0);
            var expediente = PeriodoExpediente.Criar(profissional.Id, dia, inicio, fim);
            profissionalRepositorio.AdicionarExpediente(expediente);

        }
        await profissionalRepositorio.Salvar();
        return profissional;
    }

    public async Task<Profissional> Ativar(Guid profissionalId)
    {
        var profissional = await BuscarOuFalhar(profissionalId);
        profissional.Ativar();
        await profissionalRepositorio.Salvar();
        return profissional;

    }
    public async Task<Profissional> Desativar(Guid profissionalId)
    {
        var profissional = await BuscarOuFalhar(profissionalId);
        profissional.Desativar();
        await profissionalRepositorio.Salvar();
        return profissional;
    }
    private async Task<Profissional> BuscarOuFalhar(Guid profissionalId)
    {
        var res = await profissionalRepositorio.BuscarPorId(profissionalId) ?? throw new NotFoundException("Profissional não Localizado");
        return res;
    }
}