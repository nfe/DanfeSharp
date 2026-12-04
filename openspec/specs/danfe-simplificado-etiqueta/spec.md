# danfe-simplificado-etiqueta Specification

## Purpose

Define como o `nfe/DanfeSharp` renderiza o **DANFE Simplificado – Etiqueta**: documento auxiliar da NF-e **modelo 55** emitida com `tpImp=3`. A classe dedicada é `DanfeSimplificadoEtiqueta`. Ela consome o `DanfeViewModel` compartilhado e gera uma página única de 100 × 150 mm (etiqueta de transporte).

**Base normativa:** NT 2020.004 v1.10 e Ajuste SINIEF 07/05, cláusula nona, §§ 5º-A e 15-A. Uso: venda a varejo ao consumidor final em comércio eletrônico, telemarketing e processos semelhantes. O documento fica fixado na embalagem. A NT exige largura mínima de 55 mm, fonte de 6 pt ou mais e títulos dos campos em negrito e maiúsculas.

## Requirements

### Requirement: Campos obrigatórios da NT

A etiqueta SHALL exibir:
- o título "DANFE SIMPLIFICADO - ETIQUETA";
- o emitente: razão social, CNPJ, IE e UF;
- o tipo de operação ("0 - ENTRADA" ou "1 - SAÍDA"), a série, o número e a data de emissão;
- o destinatário: razão social, CNPJ/CPF, IE quando existir, e UF;
- a chave de acesso formatada e o código de barras CODE-128C;
- o protocolo de autorização de uso.

#### Scenario: Etiqueta com todos os campos

- **GIVEN** um `DanfeViewModel` autorizado, com emitente e destinatário preenchidos
- **WHEN** o PDF é gerado
- **THEN** o texto extraído contém cada campo obrigatório, com os títulos em maiúsculas

#### Scenario: Destinatário sem IE

- **GIVEN** um destinatário sem `Ie`
- **WHEN** o PDF é gerado
- **THEN** a etiqueta é gerada sem erro e sem IE do destinatário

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

Em emissão diferente da normal, a etiqueta SHALL imprimir o campo "DADOS DA CONTINGÊNCIA", com o tipo, o início e a justificativa (`TextoReservadoFisco()`). O protocolo do EPEC não está no `DanfeViewModel` e fica para uma mudança futura.

#### Scenario: EPEC

- **GIVEN** `TipoEmissao = ContingenciaDPEC` (tpEmis 4, EPEC)
- **WHEN** o PDF é gerado
- **THEN** o texto contém "DADOS DA CONTINGÊNCIA" e "CONTINGÊNCIA DPEC"

#### Scenario: Emissão normal

- **GIVEN** `TipoEmissao = Normal`
- **THEN** o campo de contingência não aparece

### Requirement: Marcas d'água

Em homologação (`TipoAmbiente = 2`), a etiqueta SHALL imprimir "SEM VALOR FISCAL / AMBIENTE DE HOMOLOGAÇÃO". Na nota cancelada, SHALL imprimir "DOCUMENTO / CANCELADO". As marcas SHALL ficar na área livre abaixo do código de barras, sem cobrir campos. Com as duas marcas, cada uma ocupa uma faixa própria.

#### Scenario: Homologação

- **GIVEN** `TipoAmbiente = 2`
- **THEN** a marca de homologação fica abaixo do código de barras

#### Scenario: Homologação e cancelada

- **GIVEN** `TipoAmbiente = 2` e `IsCancelled = true`
- **THEN** as duas marcas aparecem em faixas diferentes

### Requirement: Validação de entrada

O construtor SHALL lançar `ArgumentNullException` com view model nulo e `ArgumentException` sem chave de acesso. `Gerar()` SHALL lançar `InvalidOperationException` na segunda chamada.
