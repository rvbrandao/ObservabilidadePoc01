# Observabilidade com Prometheus e Grafana

Este projeto demonstra a implementação de observabilidade em uma aplicação ASP.NET Core usando Prometheus para coleta de métricas e Grafana para visualização.

## Arquitetura

A aplicação consiste em 4 serviços executados via Docker Compose:

- **API (.NET 9)**: Aplicação ASP.NET Core que expõe endpoints e métricas
- **Redis**: Cache em memória para armazenar dados temporários
- **Prometheus**: Sistema de monitoramento e coleta de métricas
- **Grafana**: Plataforma de visualização de métricas e dashboards

## Pré-requisitos

- Docker e Docker Compose instalados
- .NET 9 SDK (opcional, apenas para desenvolvimento local)
- Portas disponíveis: 5000 (API), 6379 (Redis), 9090 (Prometheus), 3000 (Grafana)

## Como Executar a Aplicação

### 1. Iniciar todos os serviços

```bash
docker-compose up -d
```

Este comando irá:
- Fazer o build da aplicação .NET
- Iniciar o Redis
- Iniciar o Prometheus
- Iniciar o Grafana
- Criar a rede `observability` para comunicação entre os containers

### 2. Verificar status dos containers

```bash
docker-compose ps
```

Você deve ver todos os 4 serviços com status "Up":
```
NAME                           STATUS
observabilidade-api-1          Up
observabilidade-redis-1        Up
observabilidade-prometheus-1   Up
observabilidade-grafana-1      Up
```

### 3. Verificar logs (opcional)

Para verificar se tudo está funcionando corretamente:

```bash
# Ver logs de todos os serviços
docker-compose logs

# Ver logs apenas da API
docker-compose logs api

# Seguir logs em tempo real
docker-compose logs -f api
```

## Endpoints da Aplicação

### Endpoint Principal - Consulta com Cache

**GET** `/data/{key}`

Consulta um valor pelo cache. Se não existir, gera um novo valor e armazena no Redis por 2 minutos.

**Exemplo:**
```bash
curl http://localhost:5000/data/teste
```

**Resposta (cache miss - primeira consulta):**
```json
{
  "source": "db",
  "value": "valor-gerado-131045"
}
```

**Resposta (cache hit - consulta subsequente):**
```json
{
  "source": "cache",
  "value": "valor-gerado-131045"
}
```

### Endpoint de Métricas

**GET** `/metrics`

Expõe métricas no formato Prometheus para coleta automática.

**Exemplo:**
```bash
curl http://localhost:5000/metrics
```

**Métricas customizadas expostas:**
- `cache_hits_total` - Total de acertos no cache
- `cache_misses_total` - Total de falhas no cache

**Métricas do ASP.NET Core (automáticas):**
- `microsoft_aspnetcore_hosting_http_server_request_duration` - Duração das requisições HTTP
- `microsoft_aspnetcore_hosting_http_server_active_requests` - Requisições HTTP ativas
- `process_cpu_seconds_total` - Uso de CPU
- `process_working_set_bytes` - Uso de memória

## Testando a Aplicação

### Teste básico - Cache Miss e Cache Hit

```bash
# Primeira requisição - cache miss
curl http://localhost:5000/data/produto1

# Segunda requisição (dentro de 2 minutos) - cache hit
curl http://localhost:5000/data/produto1

# Requisição para outra chave - cache miss
curl http://localhost:5000/data/produto2
```

### Gerar carga para teste

```bash
# Loop para gerar várias requisições
for i in {1..10}; do
  curl http://localhost:5000/data/teste$i
  sleep 1
done

# Gerar cache hits
for i in {1..10}; do
  curl http://localhost:5000/data/teste$i
  sleep 1
done
```

### Verificar métricas customizadas

```bash
curl http://localhost:5000/metrics | grep cache
```

Saída esperada:
```
cache_hits_total 10
cache_misses_total 10
```

## Acessando as Ferramentas de Monitoramento

### Prometheus

**URL:** http://localhost:9090

**O que fazer:**
1. Acesse a interface web
2. No campo de busca, digite: `cache_hits_total`
3. Clique em **Execute**
4. Veja o gráfico e o valor atual

**Queries úteis:**
```promql
# Total de cache hits
cache_hits_total

# Total de cache misses
cache_misses_total

# Taxa de cache hit (%)
rate(cache_hits_total[1m]) / (rate(cache_hits_total[1m]) + rate(cache_misses_total[1m])) * 100

# Taxa de requisições HTTP por minuto
rate(microsoft_aspnetcore_hosting_http_server_request_duration_count[1m])

# Latência P95 (95º percentil)
histogram_quantile(0.95, rate(microsoft_aspnetcore_hosting_http_server_request_duration_bucket[5m]))
```

**Verificar targets:**
- Acesse: http://localhost:9090/targets
- Verifique se o target `dotnet-api` está com status **UP**

### Grafana

**URL:** http://localhost:3000

**Credenciais:**
- **Usuário:** admin
- **Senha:** admin

#### Configuração Inicial

**1. Adicionar Datasource (primeira vez):**
1. Acesse Configuration → Data Sources
2. Clique em **Add data source**
3. Selecione **Prometheus**
4. Configure:
   - **Name:** Prometheus
   - **URL:** `http://prometheus:9090` (importante: use o nome do serviço, não localhost)
5. Clique em **Save & Test**
6. Deve aparecer: "Data source is working" ✓

**2. Importar Dashboard:**
1. Clique no ícone **"+"** ou **Dashboards** no menu lateral
2. Clique em **Import**
3. Clique em **Upload JSON file**
4. Selecione o arquivo: `grafana-dashboard.json`
5. Selecione o datasource **Prometheus**
6. Clique em **Import**

#### Painéis Disponíveis no Dashboard

O dashboard "Observabilidade - Cache & Performance" contém 6 painéis:

1. **Cache Hits Total**
   - Tipo: Stat (número)
   - Mostra o total acumulado de cache hits

2. **Cache Misses Total**
   - Tipo: Stat (número)
   - Mostra o total acumulado de cache misses

3. **Cache Hit Rate (%)**
   - Tipo: Gauge (medidor)
   - Mostra a taxa de acerto do cache em percentual
   - Verde (>80%), Amarelo (50-80%), Vermelho (<50%)

4. **Cache Performance (rate per minute)**
   - Tipo: Time series (gráfico de linha)
   - Compara hits vs misses ao longo do tempo

5. **HTTP Requests (per minute)**
   - Tipo: Time series
   - Mostra a taxa de requisições HTTP por minuto

6. **HTTP Request Duration**
   - Tipo: Time series
   - Mostra a latência das requisições (P50 e P95)

#### Dicas de Uso do Grafana

- **Refresh automático:** Configure no canto superior direito (ex: 5s, 10s, 30s)
- **Período de tempo:** Ajuste o range de tempo (ex: Last 5 minutes, Last 15 minutes)
- **Zoom:** Clique e arraste em qualquer gráfico para dar zoom
- **Fullscreen:** Clique no título do painel → View
- **Editar query:** Clique no título do painel → Edit

## Workflow Completo de Teste

### Cenário: Testar e Visualizar Métricas

```bash
# 1. Subir a aplicação
docker-compose up -d

# 2. Aguardar serviços iniciarem (cerca de 10 segundos)
sleep 10

# 3. Gerar requisições - cache misses
curl http://localhost:5000/data/produto1
curl http://localhost:5000/data/produto2
curl http://localhost:5000/data/produto3

# 4. Gerar requisições - cache hits
curl http://localhost:5000/data/produto1
curl http://localhost:5000/data/produto2
curl http://localhost:5000/data/produto3

# 5. Verificar métricas na API
curl http://localhost:5000/metrics | grep cache

# 6. Abrir Grafana no navegador
# http://localhost:3000
# Login: admin / admin

# 7. Visualizar dashboard e observar:
# - Cache Hits: 3
# - Cache Misses: 3
# - Cache Hit Rate: ~50%
```

## Parando a Aplicação

### Parar containers (mantém dados)

```bash
docker-compose stop
```

### Parar e remover containers

```bash
docker-compose down
```

### Remover tudo incluindo volumes e imagens

```bash
docker-compose down -v --rmi all
```

## Troubleshooting

### Problema: Container da API não inicia

**Verificar logs:**
```bash
docker-compose logs api
```

**Solução comum:** Rebuild da imagem
```bash
docker-compose build api
docker-compose up -d
```

### Problema: Grafana não conecta ao Prometheus

**Erro:** "Post http://localhost:9090/api/v1/query: connection refused"

**Solução:** No datasource do Grafana, use `http://prometheus:9090` (nome do serviço Docker), não `localhost`

### Problema: Dashboard mostra "No data"

1. Verifique se a API está expondo métricas:
   ```bash
   curl http://localhost:5000/metrics
   ```

2. Verifique se o Prometheus está coletando:
   - Acesse: http://localhost:9090/targets
   - Status deve ser **UP**

3. Teste a query diretamente no Prometheus:
   - Acesse: http://localhost:9090
   - Digite: `cache_hits_total`
   - Clique em **Execute**

4. Se Prometheus está OK mas Grafana não mostra dados:
   - Verifique o datasource no Grafana
   - Recarregue a página do dashboard
   - Ajuste o período de tempo para "Last 5 minutes"

### Problema: Porta já em uso

**Erro:** "port is already allocated"

**Solução:** Altere as portas no `docker-compose.yml`:
```yaml
ports:
  - "5001:8080"  # Mude 5000 para 5001, por exemplo
```

## Estrutura do Projeto

```
Observabilidade/
├── Program.cs                  # Código da aplicação .NET
├── Observabilidade.csproj      # Configuração do projeto .NET
├── Dockerfile                  # Build da imagem Docker
├── docker-compose.yml          # Orquestração dos containers
├── prometheus.yml              # Configuração do Prometheus
├── grafana-dashboard.json      # Dashboard do Grafana
└── README.md                   # Esta documentação
```

## Métricas Monitoradas

### Métricas Customizadas

| Métrica | Tipo | Descrição |
|---------|------|-----------|
| `cache_hits_total` | Counter | Total de consultas que encontraram dados no cache |
| `cache_misses_total` | Counter | Total de consultas que não encontraram dados no cache |

### Métricas do ASP.NET Core (Built-in)

| Métrica | Tipo | Descrição |
|---------|------|-----------|
| `microsoft_aspnetcore_hosting_http_server_request_duration` | Histogram | Duração das requisições HTTP em segundos |
| `microsoft_aspnetcore_hosting_http_server_active_requests` | Gauge | Número de requisições HTTP ativas |
| `microsoft_aspnetcore_routing_aspnetcore_routing_match_attempts` | Counter | Tentativas de match de rotas |
| `process_cpu_seconds_total` | Counter | Total de tempo de CPU usado |
| `process_working_set_bytes` | Gauge | Memória física em uso (working set) |

---

**Desenvolvido com .NET 9, Prometheus, Grafana e Redis**
