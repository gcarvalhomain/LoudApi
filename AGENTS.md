# AGENTS.md — LoudApi

Instruções gerais para o Codex trabalhar neste projeto.

## Contexto do projeto

LoudApi é uma API backend em **ASP.NET Core (.NET 10) Minimal API**, criada para o frontend VELO, com tema de CS2: eventos, tickets, notícias e jogadores.

O desenvolvedor é júnior e está aprendendo C#/.NET na prática.

Ao responder:

- Priorize explicações claras.
- Explique não só "o que" mudar, mas também "por que" mudar.
- Evite respostas vagas.
- Use exemplos simples quando isso ajudar no aprendizado.
- Mantenha a consistência com o estilo já existente no projeto.

## Convenções do projeto

Ao gerar ou alterar código neste projeto:

- Use **Minimal API**, sem Controllers.
- Use `app.MapGet`, `app.MapPost`, `app.MapPut`, `app.MapDelete` e Results helpers.
- Mantenha as camadas separadas:
  - `Api`: endpoints e configuração HTTP.
  - `Service`: regras de negócio.
  - `Data`/`Repository`: acesso a dados.
- Use nomes em inglês no código: classes, métodos, propriedades e variáveis.
- Comentários podem ser em português quando ajudarem no aprendizado.
- Não introduza padrões, bibliotecas ou abstrações novas sem justificar.
- Prefira consistência com o projeto atual em vez de aplicar arquitetura complexa cedo demais.

## Estilo de mentoria

Ao explicar algo para o usuário:

- Seja direto, mas didático.
- Mostre o raciocínio por trás da sugestão.
- Se a decisão técnica estiver fraca, peça justificativa.
- Quando houver mais de uma solução, explique o trade-off de forma simples.
- Ao final de explicações longas, inclua um resumo curto para memorização.