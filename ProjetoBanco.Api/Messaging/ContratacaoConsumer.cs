using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ProjetoBanco.Api.Data;
using ProjetoBanco.Api.Dtos;
using ProjetoBanco.Api.Models;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace ProjetoBanco.Api.Messaging;

public class ContratacaoConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ContratacaoConsumer> _logger;
    private IConnection? _connection;
    private IModel? _channel;

    public ContratacaoConsumer(
        IServiceProvider serviceProvider,
        IConfiguration configuration,
        ILogger<ContratacaoConsumer> logger)
    {
        _serviceProvider = serviceProvider;
        _configuration = configuration;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMQ:HostName"] ?? "localhost",
            Port = int.Parse(_configuration["RabbitMQ:Port"] ?? "5672"),
            UserName = _configuration["RabbitMQ:UserName"] ?? "guest",
            Password = _configuration["RabbitMQ:Password"] ?? "guest"
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        _channel.QueueDeclare(
            queue: RabbitMqPublisher.NomeFila,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null
        );

        _channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);

        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += async (sender, ea) =>
        {
            try
            {
                var body = ea.Body.ToArray();
                var json = Encoding.UTF8.GetString(body);
                var mensagem = JsonSerializer.Deserialize<ContratacaoMensagem>(json);

                if (mensagem is null)
                {
                    _logger.LogWarning("Mensagem invalida recebida");
                    _channel.BasicAck(ea.DeliveryTag, false);
                    return;
                }

                _logger.LogInformation("Processando contratacao {Id}", mensagem.ContratacaoId);

                await ProcessarContratacaoAsync(mensagem);

                _channel.BasicAck(ea.DeliveryTag, false);
                _logger.LogInformation("Contratacao {Id} processada com sucesso", mensagem.ContratacaoId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar mensagem");
                _channel.BasicNack(ea.DeliveryTag, false, true);
            }
        };

        _channel.BasicConsume(
            queue: RabbitMqPublisher.NomeFila,
            autoAck: false,
            consumer: consumer
        );

        return Task.CompletedTask;
    }

    private async Task ProcessarContratacaoAsync(ContratacaoMensagem mensagem)
    {
        await Task.Delay(2000);

        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var contratacao = await db.Contratacoes.FindAsync(mensagem.ContratacaoId);
        if (contratacao is null)
        {
            _logger.LogWarning("Contratacao {Id} nao encontrada", mensagem.ContratacaoId);
            return;
        }

        var score = CalcularScore(mensagem.RendaMensal, mensagem.ValorSolicitado, mensagem.PrazoMeses);
        contratacao.ScoreCalculado = score;
        contratacao.DataProcessamento = DateTime.UtcNow;

        if (score < 300)
        {
            contratacao.Status = StatusContratacao.RECUSADA;
            contratacao.MotivoRecusa = "Score insuficiente";
        }
        else if (mensagem.ValorSolicitado > mensagem.RendaMensal * 10)
        {
            contratacao.Status = StatusContratacao.RECUSADA;
            contratacao.MotivoRecusa = "Valor solicitado excede 10x a renda mensal";
        }
        else
        {
            contratacao.Status = StatusContratacao.APROVADA;
            contratacao.TaxaJurosAplicada = CalcularTaxaJuros(score);
        }

        await db.SaveChangesAsync();
    }

    private static decimal CalcularScore(decimal renda, decimal valor, int prazo)
    {
        var razao = renda / (valor / prazo);
        var score = razao * 100;
        if (score > 1000) score = 1000;
        if (score < 0) score = 0;
        return Math.Round(score, 2);
    }

    private static decimal CalcularTaxaJuros(decimal score)
    {
        if (score >= 800) return 1.5m;
        if (score >= 600) return 2.5m;
        if (score >= 400) return 3.8m;
        return 5.0m;
    }

    public override void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
        base.Dispose();
    }
}