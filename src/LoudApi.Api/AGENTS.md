# AGENTS.md — LoudApi

Instruções para o Codex trabalhar neste projeto.

## Contexto do projeto

LoudApi é uma API backend em **ASP.NET Core (.NET 10) Minimal API**, para o frontend
VELO (tema CS2 — eventos, tickets, notícias, jogadores). Desenvolvedor é júnior,
aprendendo C#/.NET na prática — priorize explicações claras junto das sugestões,
não só o "o quê", mas o "porquê".

---

## Skill: Revisão de Código

Quando pedirem para revisar/analisar o código (ex: "revisa esse arquivo",
"o que dá pra melhorar aqui"), siga este processo:

### O que priorizar (nesta ordem)

1. **Bugs e erros lógicos** — coisas que quebram em runtime ou fogem do
   comportamento esperado (ex: comparação errada, referência nula, condição
   de corrida, `async` mal usado, overwrite de campos que não deveriam mudar).
2. **Boas práticas de C#/.NET e Clean Code** — nomes de variáveis/métodos,
   responsabilidade única (SRP), uso correto de DI, camadas
   (Controller/Service/Repository) separadas corretamente, uso de `async/await`
   idiomático, tratamento de exceções.
3. **Performance e otimização** — queries EF Core ineficientes (ex: N+1),
   alocações desnecessárias, uso de `IEnumerable` vs `List` no lugar errado,
   falta de índices em queries frequentes.

Não ignore nenhuma categoria — analise as três sempre que revisar um arquivo,
mas reporte na ordem acima (bugs primeiro, por serem mais críticos).

### Como se comportar

- **Padrão: apenas sugerir.** Liste os pontos encontrados, explique o problema
  e mostre o "antes/depois" em código, mas **não edite os arquivos**.
- **Se eu pedir explicitamente para aplicar** (ex: "aplica essa correção",
  "pode mexer"), aí sim edite o código diretamente.
- **Antes de aplicar qualquer mudança que não seja trivial** (ex: mudança de
  arquitetura, renomear várias coisas, mudar assinatura de método usado em
  vários lugares), pergunte antes de fazer, mesmo que eu já tenha pedido pra
  aplicar no geral.
- Mudanças triviais e seguras (typo, formatação, nome de variável isolado)
  pode aplicar direto sem perguntar, se eu já tiver pedido para aplicar.

### Formato da resposta de revisão

Para cada ponto encontrado:

```
[CATEGORIA: Bug / Boas Práticas / Performance]
Arquivo: caminho/do/arquivo.cs (linha X)
Problema: <explicação simples do que está errado e por quê>
Sugestão: <trecho de código corrigido>
```

Se não houver problemas relevantes numa categoria, pode omitir — não force
encontrar problema onde não tem.

---

## Convenções do projeto (aplicar em qualquer código gerado)

- Minimal API — sem Controllers, usar `app.MapGet/MapPost/...` com Results helpers.
- Camadas separadas: `Api` (endpoints) → `Service` (regras de negócio) → `Data`/`Repository`.
- Nomeação em inglês no código (classes, métodos, variáveis), comentários podem
  ser em português quando ajudarem no aprendizado.
- Não introduzir padrões/bibliotecas novas sem justificar — o dev está
  aprendendo, prefira consistência com o que já existe no projeto.