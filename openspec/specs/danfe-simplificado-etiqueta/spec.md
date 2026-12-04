# danfe-simplificado-etiqueta Specification

## Purpose

Define como o `nfe/DanfeSharp` renderiza o **DANFE Simplificado – Etiqueta**: documento auxiliar da NF-e **modelo 55** emitida com `tpImp=3`. A classe dedicada é `DanfeSimplificadoEtiqueta`. Ela consome o `DanfeViewModel` compartilhado e gera uma página única de 100 × 150 mm (etiqueta de transporte).

**Base normativa:** NT 2020.004 v1.10 e Ajuste SINIEF 07/05, cláusula nona, §§ 5º-A e 15-A. Uso: venda a varejo ao consumidor final em comércio eletrônico, telemarketing e processos semelhantes. O documento fica fixado na embalagem. A NT exige largura mínima de 55 mm, fonte de 6 pt ou mais e títulos dos campos em negrito e maiúsculas.

## Requirements

### Requirement: Campos obrigatórios da NT

A etiqueta SHALL exibir:
- o título "DANFE SIMPLIFICADO – ETIQUETA" (com travessão, como na NT);
- o emitente: razão social, CNPJ/CPF (título "CNPJ / CPF"), IE e UF;
- o tipo de operação ("0 - ENTRADA" ou "1 - SAÍDA"), a série, o número e a data de emissão;
- o destinatário/remetente ("DESTINATÁRIO / REMETENTE", como no DANFE retrato): razão social, CNPJ/CPF, IE quando existir, e UF;
- a chave de acesso formatada e o código de barras CODE-128C;
- o protocolo de autorização de uso.

Fonte de 6 pt ou mais em todo o texto e títulos dos campos em negrito e maiúsculas. Texto que não cabe na linha é reduzido até 6 pt e depois cortado com "..." (razão social), exceto a justificativa da contingência, que ocupa várias linhas.

#### Scenario: Etiqueta com todos os campos

- **GIVEN** um `DanfeViewModel` autorizado, com emitente e destinatário preenchidos
- **WHEN** o PDF é gerado
- **THEN** o texto extraído contém cada campo obrigatório, com os títulos em maiúsculas

#### Scenario: Destinatário sem IE

- **GIVEN** um destinatário sem `Ie`
- **WHEN** o PDF é gerado
- **THEN** a etiqueta é gerada sem erro e sem IE do destinatário

#### Scenario: Fonte mínima e títulos em negrito

- **GIVEN** razão social de 120 caracteres e contingência EPEC
- **WHEN** o PDF é gerado
- **THEN** nenhum caractere sai com menos de 6 pt e os títulos dos campos saem em Helvetica-Bold

### Requirement: Finalidade da Nota de Crédito e da Nota de Débito

Na NF-e com `finNFe = 5` (Nota de Crédito) ou `finNFe = 6` (Nota de Débito), a etiqueta SHALL exibir o campo "FINALIDADE" com "NOTA DE CRÉDITO" ou "NOTA DE DÉBITO", como o DANFE retrato troca "DANFE" pelo tipo da nota. Nas outras finalidades, o campo não aparece.

#### Scenario: Nota de Crédito

- **GIVEN** um `DanfeViewModel` com `Finalidade = 5`
- **WHEN** o PDF é gerado
- **THEN** o texto extraído contém "FINALIDADE" e "NOTA DE CRÉDITO"

#### Scenario: Nota normal

- **GIVEN** um `DanfeViewModel` com `Finalidade = 1`
- **WHEN** o PDF é gerado
- **THEN** o texto extraído não contém "FINALIDADE"

### Requirement: Posição da chave de acesso e do código de barras

A NT 2020.004 pede a chave de acesso e o código de barras no canto superior direito do papel. A etiqueta SHALL imprimir o código de barras logo abaixo do título e a chave de acesso logo abaixo do código de barras, na largura útil da etiqueta, acima de todos os outros campos.

#### Scenario: Chave no topo

- **WHEN** o PDF é gerado
- **THEN** o topo de "CHAVE DE ACESSO" fica abaixo do título, acima de "EMITENTE" e a menos de 40 mm do topo da página

### Requirement: Valor total

A etiqueta SHALL imprimir o valor total da NF-e ("VALOR TOTAL DA NF-E"). A v1.10 da NT tornou o campo opcional. Decisão: imprimir.

#### Scenario: Valor total impresso

- **GIVEN** `CalculoImposto.ValorTotalNota = 1234,56`
- **WHEN** o PDF é gerado
- **THEN** o texto contém "R$ 1.234,56"

### Requirement: Página única de 100 × 150 mm

A etiqueta SHALL ocupar uma página de 100 × 150 mm.

#### Scenario: Tamanho da página

- **WHEN** o PDF é gerado
- **THEN** o documento tem 1 página com 283,5 × 425,2 pt

### Requirement: Contingência

Em emissão diferente da normal, a etiqueta SHALL imprimir o campo "DADOS DA CONTINGÊNCIA", com o tipo, o início e a justificativa (`TextoReservadoFisco()`). O campo SHALL ocupar quantas linhas precisar: a justificativa (`xJust`) aceita até 256 caracteres e não pode sair cortada.

Na EPEC ainda não autorizada (`TipoEmissao = ContingenciaDPEC` e `CodigoStatusReposta` 135 ou 136), o `ProtocoloAutorizacao` do view model é o protocolo do evento EPEC: a etiqueta SHALL imprimi-lo com o título "PROTOCOLO DO EVENTO EPEC". Nos demais casos, o título SHALL ser "PROTOCOLO DE AUTORIZAÇÃO DE USO". Imprimir os dois protocolos depois da autorização fica para a issue nfe/dfetech-product-invoice-api#1121.

#### Scenario: EPEC

- **GIVEN** `TipoEmissao = ContingenciaDPEC` (tpEmis 4, EPEC) e a justificativa "Ambiente da SEFAZ Autorizadora indisponível"
- **WHEN** o PDF é gerado
- **THEN** o texto contém "DADOS DA CONTINGÊNCIA", "CONTINGÊNCIA DPEC", o início e a justificativa inteira, sem "..."

#### Scenario: Justificativa de 256 caracteres

- **GIVEN** justificativa de 256 caracteres, homologação e nota cancelada
- **WHEN** o PDF é gerado
- **THEN** a justificativa sai inteira e as marcas d'água ficam abaixo dos campos, dentro da página

#### Scenario: EPEC ainda não autorizada

- **GIVEN** `TipoEmissao = ContingenciaDPEC` e `CodigoStatusReposta = 136`
- **THEN** o protocolo sai com o título "PROTOCOLO DO EVENTO EPEC"

#### Scenario: EPEC já autorizada

- **GIVEN** `TipoEmissao = ContingenciaDPEC` e `CodigoStatusReposta = 100`
- **THEN** o protocolo sai com o título "PROTOCOLO DE AUTORIZAÇÃO DE USO"

#### Scenario: Emissão normal

- **GIVEN** `TipoEmissao = Normal`
- **THEN** o campo de contingência não aparece

### Requirement: Marcas d'água

Em homologação (`TipoAmbiente = 2`), a etiqueta SHALL imprimir "SEM VALOR FISCAL / AMBIENTE DE HOMOLOGAÇÃO". Na nota cancelada (`IsCancelled` ou `CodigoStatusReposta = 101`, o mesmo critério do DANFE retrato), SHALL imprimir "DOCUMENTO / CANCELADO". As marcas SHALL ficar na área livre abaixo dos campos, sem cobrir nenhum dado. Com as duas marcas, cada uma ocupa uma faixa própria.

#### Scenario: Homologação

- **GIVEN** `TipoAmbiente = 2`
- **THEN** a marca de homologação fica abaixo dos campos

#### Scenario: Cancelada pelo cStat 101

- **GIVEN** `IsCancelled = false` e `CodigoStatusReposta = 101`
- **THEN** a etiqueta imprime "CANCELADO"

#### Scenario: Homologação e cancelada

- **GIVEN** `TipoAmbiente = 2` e `IsCancelled = true`
- **THEN** as duas marcas aparecem em faixas diferentes

### Requirement: Validação de entrada

O construtor SHALL lançar `ArgumentNullException` com view model nulo e `ArgumentException` sem chave de acesso. `Gerar()` SHALL lançar `InvalidOperationException` na segunda chamada. `Salvar(Stream)` SHALL lançar `ArgumentNullException` com stream nulo, e `Salvar(string)`, `ArgumentException` com caminho vazio.

#### Scenario: View model nulo

- **GIVEN** um view model nulo
- **WHEN** a etiqueta é construída
- **THEN** o construtor lança `ArgumentNullException`

#### Scenario: Sem chave de acesso

- **GIVEN** um view model sem `ChaveAcesso`
- **WHEN** a etiqueta é construída
- **THEN** o construtor lança `ArgumentException`

#### Scenario: Gerar duas vezes

- **GIVEN** uma etiqueta já gerada
- **WHEN** `Gerar()` é chamado de novo
- **THEN** lança `InvalidOperationException`

#### Scenario: Salvar em stream

- **GIVEN** uma etiqueta gerada
- **WHEN** `Salvar(Stream)` grava num `MemoryStream`
- **THEN** o PDF lido de volta tem 1 página de 100 mm de largura
