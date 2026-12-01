# 📚 Sistema de Gerenciamento de Papelaria

Imagine a papelaria do seu bairro: caderno, caneta, cartucho de impressora, mochila, livro de escola... tudo saindo pelo balcão o dia inteiro. Agora imagina controlar isso tudo num caderninho. Pois é, não dá.

Esse projeto nasceu pra resolver exatamente isso. É um **sistema desktop feito em C# (Windows Forms) com banco de dados MySQL** que cuida da papelaria de ponta a ponta: cadastro de produtos e clientes, estoque, vendas no caixa, compras com fornecedores, promoções, relatórios e até um registro de quem fez o quê no sistema.

![Dashboard](docs/screenshots/02_dashboard.png)

---

## 👋 Quem fez

| Nome | RA |
|---|---|
| Allan Micael Bonotte | 924107496 |
| Henrique Oliveira Aliaga | 924107734 |

---

## 🤔 O que o sistema faz?

Resumindo bem: **tudo o que uma papelaria precisa no dia a dia.** Detalhando:

- **Login de verdade.** Cada pessoa entra com o próprio usuário, e a senha nunca fica salva em texto puro no banco. Ela vira um hash SHA-256 com "tempero" (salt).
- **Cada um vê só o que pode.** Tem três perfis: **Administrador** (vê tudo), **Gerente** (quase tudo) e **Vendedor** (caixa, clientes e consulta de estoque). O menu se adapta sozinho a quem logou.
- **Cadastros completos (CRUDs)** de clientes, produtos, categorias, fornecedores, usuários e promoções, com pesquisa enquanto você digita, validação de campos (CPF/CNPJ é conferido de verdade) e botão pra exportar pra Excel ou PDF.
- **Controle de estoque esperto.** Mostra o saldo de cada produto, o estoque mínimo e onde ele está guardado, e destaca em vermelho o que está acabando. Toda entrada e saída fica registrada com motivo, data e quem fez.
- **Caixa (PDV) rapidinho.** Lê código de barras, soma tudo sozinho, aplica promoção automaticamente, aceita desconto extra, calcula o troco e, quando você finaliza, **já dá baixa no estoque**.
- **Histórico de vendas** com filtros por data, cliente e status. Dá pra ver os itens de cada venda e cancelar uma (os produtos voltam pro estoque na hora).
- **Relatórios com gráfico:** faturamento por dia, produtos campeões de venda, vendas por categoria e por forma de pagamento.
- **Pedidos de compra:** você pede ao fornecedor e, quando a mercadoria chega, clica em "Receber" e o estoque é abastecido automaticamente.
- **Dashboard** logo na entrada, com os números que importam: vendas de hoje, faturamento do mês, produtos acabando e por aí vai.
- **Auditoria:** quem fez login, quem vendeu, quem alterou preço... fica tudo anotado.

## 🎯 Pra que serve?

O objetivo é tirar a papelaria do improviso. Com o sistema, o dono sabe **o que tem na prateleira, o que está vendendo, quanto está faturando e o que precisa comprar**, sem depender de planilha solta ou memória. E tudo isso com o banco cuidando pra que os dados não fiquem bagunçados: não dá pra vender o que não existe no estoque, nem cadastrar dois clientes com o mesmo CPF.

---

## 🧰 Com o que foi feito

| Pra quê | O quê |
|---|---|
| Linguagem e telas | C# 12 + .NET 8 + Windows Forms |
| Banco de dados | MySQL 8 (também roda no MariaDB do XAMPP) |
| Conversar com o banco | [MySqlConnector](https://mysqlconnector.net/), sempre com SQL parametrizado e padrão DAO |
| Gerar PDF | [QuestPDF](https://www.questpdf.com/) (licença Community, gratuita) |
| Gerar Excel | [ClosedXML](https://github.com/ClosedXML/ClosedXML) |
| Gráficos | Feitos na mão com GDI+ (`Util/GraficoBarras.cs`), sem biblioteca extra |
| Modelagem | MER na notação de Chen + modelo físico, tudo num PDF |
| Versionamento | Git e GitHub |

---

## 🗂️ Como o projeto está organizado

```
PapelariaSistema/
├── database/
│   └── papelaria.sql              # O banco inteiro: tabelas, views, índices e dados de teste
├── docs/
│   ├── Modelagem_Banco_Papelaria.pdf   # O PDF com MER + modelo físico + dicionário de dados
│   ├── modelagem.html             # De onde o PDF é gerado
│   └── screenshots/               # As imagens que você vê aqui embaixo
├── src/
│   ├── Papelaria.sln              # Abre isso no Visual Studio
│   └── PapelariaApp/
│       ├── Conexao/               # A classe que conecta no banco (ConexaoBD)
│       ├── Model/                 # As "coisas" do sistema: Cliente, Produto, Venda...
│       ├── DAO/                   # Quem conversa com o banco (um DAO por entidade)
│       ├── Forms/                 # As telas
│       ├── Util/                  # Ajudantes: tema, validação, sessão, exportação, gráficos
│       ├── appsettings.json       # Onde fica a configuração da conexão
│       └── Program.cs             # Onde tudo começa
└── README.md                      # Você está aqui 👋
```

**A lógica das camadas, em português claro:** as telas (`Forms`) não falam com o banco diretamente. Elas pedem as coisas pros `DAO`s, que trabalham com os objetos do `Model` e usam a `ConexaoBD` pra chegar no MySQL.

O `BaseDAO` é o "faz-tudo" dessa conversa: monta os comandos parametrizados, abre e fecha transações e traduz os erros do MySQL pra mensagens que um ser humano entende ("Já existe um registro com esse valor" em vez de "Error 1062: Duplicate entry").

Já o `FrmCadastroBase` é o molde de todas as telas de cadastro. Ele resolve o fluxo Novo → Salvar → Excluir uma vez só, e cada tela só diz quais campos tem. Menos código repetido, menos bug.

---

## 🧩 O banco de dados

📄 **A modelagem completa está aqui:** [`docs/Modelagem_Banco_Papelaria.pdf`](docs/Modelagem_Banco_Papelaria.pdf). Tem o MER com as cardinalidades, a lista de entidades e atributos, o modelo físico, o dicionário de dados e o porquê de cada decisão.

Alguns números pra ter noção do tamanho:

- **19 tabelas**, **24 chaves estrangeiras** e **3 views**
- Regras de `UNIQUE` (nada de CPF ou código de barras repetido) e de `CHECK` (nada de preço negativo nem estoque abaixo de zero)
- Índices nas colunas mais pesquisadas, pra busca não ficar lenta

### Os relacionamentos muitos-para-muitos (N:N)

O trabalho pedia pelo menos 3. Fizemos **5**:

| Relacionamento | Tabela do meio | O que ela guarda |
|---|---|---|
| Venda ↔ Produto | `itens_venda` | quantidade, preço na hora da venda, desconto, promoção usada, subtotal |
| Fornecedor ↔ Produto | `produto_fornecedor` | código do produto no fornecedor, preço de custo, prazo de entrega |
| Promoção ↔ Produto | `promocao_produto` | quais produtos entram em cada promoção |
| Pedido de Compra ↔ Produto | `itens_pedido_compra` | quantidade, custo unitário, subtotal |
| Perfil ↔ Permissão | `perfil_permissao` | o que cada perfil pode acessar |

E aqui o desenho geral de como as tabelas se conectam (o GitHub desenha sozinho 👇):

```mermaid
erDiagram
  perfis ||--o{ usuarios : possui
  perfis ||--o{ perfil_permissao : ""
  permissoes ||--o{ perfil_permissao : ""
  categorias ||--o{ produtos : classifica
  produtos ||--|| estoque : tem
  produtos ||--o{ produto_fornecedor : ""
  fornecedores ||--o{ produto_fornecedor : ""
  produtos ||--o{ movimentacoes_estoque : movimenta
  usuarios ||--o{ movimentacoes_estoque : registra
  clientes |o--o{ vendas : realiza
  usuarios ||--o{ vendas : efetua
  formas_pagamento ||--o{ vendas : quita
  vendas ||--o{ itens_venda : contem
  produtos ||--o{ itens_venda : ""
  promocoes |o--o{ itens_venda : "aplicada"
  promocoes ||--o{ promocao_produto : ""
  produtos ||--o{ promocao_produto : ""
  fornecedores ||--o{ pedidos_compra : atende
  usuarios ||--o{ pedidos_compra : solicita
  pedidos_compra ||--o{ itens_pedido_compra : inclui
  produtos ||--o{ itens_pedido_compra : ""
  vendas |o--o{ movimentacoes_estoque : origina
  pedidos_compra |o--o{ movimentacoes_estoque : origina
  usuarios |o--o{ auditoria : gera
```

### Por que modelamos assim?

Algumas escolhas merecem explicação:

- **Normalizamos até a 3ª Forma Normal.** Categoria, perfil e forma de pagamento têm tabela própria, em vez de virar texto repetido em mil linhas. Coisas que podem ter vários valores (como os vários fornecedores de um produto) viraram tabelas de ligação.
- **O preço fica gravado no item da venda.** Parece redundante, mas não é: se o caderno passar de R$ 29,90 pra R$ 34,90 amanhã, a venda de ontem tem que continuar mostrando R$ 29,90. É histórico, não pode mudar.
- **Estoque é uma tabela separada do produto (1:1).** O cadastro do produto quase não muda; o saldo muda a cada venda. Separar os dois deixa tudo mais organizado e abre caminho pra, no futuro, ter mais de um depósito.
- **Toda mexida no estoque deixa rastro.** Não existe "o estoque mudou e ninguém sabe por quê": cada entrada ou saída registra tipo, quantidade, motivo, usuário e de onde veio (venda ou pedido de compra).
- **Operações importantes são tudo-ou-nada (transações).** Se uma venda tem 5 itens e o 5º não tem estoque, **nada** é gravado: nem a venda, nem a baixa dos outros 4. Também usamos `SELECT ... FOR UPDATE` pra dois caixas não venderem a última unidade ao mesmo tempo.
- **A gente não apaga história.** Se você tenta excluir um cliente que já comprou, o sistema **inativa** ele em vez de apagar, porque senão as vendas antigas ficariam "órfãs".
- **Segurança em primeiro lugar:** senha com hash + salt, SQL 100% parametrizado (adeus, SQL Injection), permissões por perfil e auditoria.

---

## ⚙️ Instalando — passo a passo

### O que você precisa ter

1. **Windows 10 ou 11**
2. **.NET 8 SDK**: <https://dotnet.microsoft.com/download/dotnet/8.0>. Também serve o **Visual Studio 2022** com a opção *"Desenvolvimento para desktop com .NET"* marcada.
3. **MySQL 8** (pelo MySQL Installer/Workbench) **ou** o **XAMPP**, que já vem com MariaDB e phpMyAdmin
4. **Git**: <https://git-scm.com/>

### 1. Baixe o projeto

```bash
git clone https://github.com/<usuario>/PapelariaSistema.git
cd PapelariaSistema
```

### 2. Crie o banco

O arquivo `database/papelaria.sql` faz tudo sozinho: cria o banco `papelaria`, as tabelas, as views e ainda coloca dados de exemplo pra você já sair testando.

> ⚠️ Se já existir um banco chamado `papelaria`, ele vai ser **apagado e recriado**.

Escolha o jeito mais confortável pra você:

**Jeito 1: pelo terminal**

```bash
# Se usa MySQL (ele vai pedir a senha do root)
mysql -u root -p < database/papelaria.sql

# Se usa XAMPP (root sem senha)
C:\xampp\mysql\bin\mysql.exe -u root < database\papelaria.sql
```

**Jeito 2: pelo MySQL Workbench.** Vá em *File → Open SQL Script*, escolha o `papelaria.sql` e clique no raiozinho ⚡.

**Jeito 3: pelo phpMyAdmin (XAMPP).** Abra <http://localhost/phpmyadmin>, vá na aba **Importar**, escolha o `papelaria.sql` e clique em **Executar**.

Quer conferir se deu certo? Roda isso:

```sql
USE papelaria;
SHOW TABLES;                       -- devem aparecer 19 tabelas + 3 views
SELECT * FROM vw_estoque_baixo;    -- produtos que estão acabando
```

### 3. Aponte o sistema pro seu banco

Abra o `src/PapelariaApp/appsettings.json`. Por padrão ele tenta o `root` **sem senha** no `localhost`, que é o padrão do XAMPP. Se o seu MySQL tem senha, é só colocar ali:

```json
{
  "ConnectionStrings": {
    "Papelaria": "Server=localhost;Port=3306;Database=papelaria;Uid=root;Pwd=SUA_SENHA;CharSet=utf8mb4;"
  }
}
```

> 💡 Esse arquivo é copiado pra pasta do executável toda vez que você compila. Se preferir, dá pra editar direto em `bin/.../appsettings.json`.

---

## ▶️ Rodando

**No Visual Studio:** abra o `src/Papelaria.sln`, espere ele baixar os pacotes (é automático) e aperte **F5**.

**No terminal:**

```bash
cd src/PapelariaApp
dotnet run
```

### Logins pra testar

| Login | Senha | Perfil | O que consegue fazer |
|---|---|---|---|
| `admin` | `admin123` | Administrador | Absolutamente tudo |
| `gerente` | `gerente123` | Gerente | Tudo, menos mexer em usuários e ver a auditoria |
| `vendedor` | `vendedor123` | Vendedor | Caixa, histórico, clientes e consulta de estoque |

Vale a pena entrar com cada um pra ver o menu mudando conforme o perfil 😉

### Atalhos do caixa (PDV)

| Tecla | Faz o quê |
|---|---|
| `F2` | Pesquisa produto pelo nome |
| `F3` | Vai pro campo de cliente |
| `F4` | Adiciona o produto |
| `F10` | Finaliza a venda |
| `Del` | Remove o item selecionado |
| `Esc` | Cancela a venda |
| `F12` | Abre o caixa de qualquer tela |

### 🔍 Quer ver o banco funcionando de verdade?

Faz esse teste rapidinho:

1. No phpMyAdmin (aba **SQL**), veja quantas canetas azuis tem no estoque:
   ```sql
   SELECT nome, quantidade FROM vw_produtos_estoque WHERE codigo_barras = '7891360000013';
   ```
2. No sistema, vá em **Nova venda (PDV)**, digite `7891360000013`, coloque quantidade 5, aperte **Enter** e depois **Finalizar venda (F10)**.
3. Rode a consulta de novo: tem 5 canetas a menos. 🎉
4. Agora dá uma olhada no que ficou registrado:
   ```sql
   SELECT * FROM vw_vendas_resumo ORDER BY id_venda DESC LIMIT 1;           -- a venda
   SELECT * FROM movimentacoes_estoque ORDER BY id_movimentacao DESC LIMIT 3; -- a baixa no estoque
   SELECT * FROM auditoria ORDER BY id_auditoria DESC LIMIT 5;              -- quem fez
   ```

### Modos extras (pra quem é curioso)

```bash
# Roda 30 testes automáticos das regras de negócio
# (atenção: ele grava dados no banco, então recrie o banco depois)
PapelariaApp.exe --autoteste resultado.txt

# Tira os prints de todas as telas sozinho
PapelariaApp.exe --screenshots docs\screenshots
```

O `--autoteste` confere coisas como:
- o total da venda bate, com promoção aplicada?
- o estoque baixou?
- se faltar estoque, a venda é desfeita inteira (rollback)?
- cancelar a venda devolve os produtos?
- receber um pedido abastece o estoque?
- CPF duplicado é barrado?

Da última vez, passou nos 30. ✅

---

## 🖼️ Como ele é por dentro

| Tela de login | Dashboard |
|---|---|
| ![Login](docs/screenshots/01_login.png) | ![Dashboard](docs/screenshots/02_dashboard.png) |

| Caixa (PDV) | Histórico de vendas |
|---|---|
| ![PDV](docs/screenshots/03_pdv_venda.png) | ![Histórico](docs/screenshots/04_historico_vendas.png) |

| Relatório de vendas | Clientes |
|---|---|
| ![Relatório](docs/screenshots/05_relatorio_vendas.png) | ![Clientes](docs/screenshots/06_clientes.png) |

| Produtos (com os fornecedores de cada um) | Categorias |
|---|---|
| ![Produtos](docs/screenshots/07_produtos.png) | ![Categorias](docs/screenshots/08_categorias.png) |

| Controle de estoque | Fornecedores |
|---|---|
| ![Estoque](docs/screenshots/09_estoque.png) | ![Fornecedores](docs/screenshots/10_fornecedores.png) |

| Pedidos de compra | Promoções |
|---|---|
| ![Compras](docs/screenshots/11_pedidos_compra.png) | ![Promoções](docs/screenshots/12_promocoes.png) |

| Usuários | Auditoria |
|---|---|
| ![Usuários](docs/screenshots/13_usuarios.png) | ![Auditoria](docs/screenshots/14_auditoria.png) |

E olha a diferença quando quem entra é o **vendedor**: o menu mostra só o que ele pode usar.

![Menu do vendedor](docs/screenshots/15_menu_vendedor.png)

---

## ✅ Checklist do trabalho

Pra facilitar a vida de quem for avaliar, aqui está onde encontrar cada requisito:

| Requisito | Onde está |
|---|---|
| Login de usuário | `Forms/FrmLogin.cs` e `DAO/UsuarioDAO.Autenticar` |
| CRUD de clientes, produtos, fornecedores, categorias e usuários | `Forms/Frm*.cs` + `DAO/*DAO.cs` |
| Controle e movimentação de estoque (entrada/saída) | `Forms/FrmEstoque.cs` e `DAO/EstoqueDAO.cs` |
| Venda com total automático e baixa no estoque | `Forms/FrmVenda.cs` e `DAO/VendaDAO.Registrar` |
| Pesquisa de clientes/produtos e filtro por categoria | Barra de pesquisa dos cadastros e do estoque |
| Produtos com estoque baixo | View `vw_estoque_baixo`, filtro na tela de Estoque e card no Dashboard |
| Histórico e relatório de vendas | `FrmHistoricoVendas.cs` e `FrmRelatorioVendas.cs` |
| Tela principal (dashboard/menu) | `FrmPrincipal.cs` e `UcDashboard.cs` |
| SQL parametrizado, tratamento de erro e validação | `BaseDAO`, `Mensagem.Executar` e `Validacao` |
| Transações nas operações críticas | `BaseDAO.EmTransacao` (venda, cancelamento, compra e estoque) |
| Pelo menos 10 tabelas, PK/FK e 3 N:N | 19 tabelas, 24 FKs e 5 N:N |
| **Extras** | Dashboard, gráficos, permissões por perfil, PDF/Excel, tema próprio, promoções e auditoria |

---

## 📄 Licença

Projeto acadêmico, feito pra aprender (e com bastante café ☕). Fique à vontade pra estudar o código!
