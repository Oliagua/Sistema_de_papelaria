-- =====================================================================
--  SISTEMA DE GERENCIAMENTO DE PAPELARIA
--  Script completo: criação do banco, tabelas, índices, views e
--  massa de dados para demonstração.
--
--  SGBD: MySQL 8.x (compatível também com MariaDB 10.4+ / XAMPP)
--  Integrantes: Allan Micael Bonotte (RA 924107496)
--               Henrique Oliveira Aliaga (RA 924107734)
--
--  Execução:  mysql -u root -p < papelaria.sql
--  Usuários de teste (login / senha):
--      admin    / admin123     (Administrador - acesso total)
--      gerente  / gerente123   (Gerente)
--      vendedor / vendedor123  (Vendedor - vendas e consultas)
-- =====================================================================

DROP DATABASE IF EXISTS papelaria;
CREATE DATABASE papelaria
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;
USE papelaria;

SET NAMES utf8mb4;

-- =====================================================================
-- 1. SEGURANÇA: PERFIS, PERMISSÕES E USUÁRIOS
-- =====================================================================

-- Perfis de acesso (Administrador, Gerente, Vendedor...)
CREATE TABLE perfis (
    id_perfil     INT AUTO_INCREMENT PRIMARY KEY,
    nome          VARCHAR(50)  NOT NULL,
    descricao     VARCHAR(200) NULL,
    CONSTRAINT uq_perfis_nome UNIQUE (nome)
) ENGINE=InnoDB;

-- Permissões (cada módulo do sistema é uma permissão)
CREATE TABLE permissoes (
    id_permissao  INT AUTO_INCREMENT PRIMARY KEY,
    codigo        VARCHAR(40)  NOT NULL,
    descricao     VARCHAR(150) NOT NULL,
    CONSTRAINT uq_permissoes_codigo UNIQUE (codigo)
) ENGINE=InnoDB;

-- N:N  Perfil <-> Permissão
CREATE TABLE perfil_permissao (
    id_perfil     INT NOT NULL,
    id_permissao  INT NOT NULL,
    PRIMARY KEY (id_perfil, id_permissao),
    CONSTRAINT fk_pp_perfil    FOREIGN KEY (id_perfil)    REFERENCES perfis(id_perfil)       ON DELETE CASCADE,
    CONSTRAINT fk_pp_permissao FOREIGN KEY (id_permissao) REFERENCES permissoes(id_permissao) ON DELETE CASCADE
) ENGINE=InnoDB;

-- Usuários do sistema (senha armazenada como SHA-256 + salt, nunca em texto puro)
CREATE TABLE usuarios (
    id_usuario    INT AUTO_INCREMENT PRIMARY KEY,
    id_perfil     INT          NOT NULL,
    nome          VARCHAR(100) NOT NULL,
    login         VARCHAR(40)  NOT NULL,
    senha_hash    CHAR(64)     NOT NULL,
    senha_salt    CHAR(32)     NOT NULL,
    email         VARCHAR(120) NULL,
    ativo         TINYINT(1)   NOT NULL DEFAULT 1,
    criado_em     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ultimo_acesso DATETIME     NULL,
    CONSTRAINT uq_usuarios_login UNIQUE (login),
    CONSTRAINT fk_usuarios_perfil FOREIGN KEY (id_perfil) REFERENCES perfis(id_perfil)
) ENGINE=InnoDB;

-- =====================================================================
-- 2. CADASTROS BÁSICOS
-- =====================================================================

CREATE TABLE clientes (
    id_cliente    INT AUTO_INCREMENT PRIMARY KEY,
    tipo_pessoa   CHAR(1)      NOT NULL DEFAULT 'F',      -- F = física, J = jurídica
    nome          VARCHAR(120) NOT NULL,
    cpf_cnpj      VARCHAR(18)  NULL,
    email         VARCHAR(120) NULL,
    telefone      VARCHAR(20)  NULL,
    logradouro    VARCHAR(150) NULL,
    numero        VARCHAR(10)  NULL,
    bairro        VARCHAR(80)  NULL,
    cidade        VARCHAR(80)  NULL,
    uf            CHAR(2)      NULL,
    cep           VARCHAR(9)   NULL,
    ativo         TINYINT(1)   NOT NULL DEFAULT 1,
    criado_em     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT uq_clientes_cpf_cnpj UNIQUE (cpf_cnpj),
    CONSTRAINT ck_clientes_tipo CHECK (tipo_pessoa IN ('F','J'))
) ENGINE=InnoDB;
CREATE INDEX ix_clientes_nome ON clientes(nome);

CREATE TABLE categorias (
    id_categoria  INT AUTO_INCREMENT PRIMARY KEY,
    nome          VARCHAR(60)  NOT NULL,
    descricao     VARCHAR(200) NULL,
    ativo         TINYINT(1)   NOT NULL DEFAULT 1,
    CONSTRAINT uq_categorias_nome UNIQUE (nome)
) ENGINE=InnoDB;

CREATE TABLE fornecedores (
    id_fornecedor INT AUTO_INCREMENT PRIMARY KEY,
    razao_social  VARCHAR(150) NOT NULL,
    nome_fantasia VARCHAR(120) NULL,
    cnpj          VARCHAR(18)  NOT NULL,
    email         VARCHAR(120) NULL,
    telefone      VARCHAR(20)  NULL,
    contato       VARCHAR(80)  NULL,
    cidade        VARCHAR(80)  NULL,
    uf            CHAR(2)      NULL,
    ativo         TINYINT(1)   NOT NULL DEFAULT 1,
    criado_em     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT uq_fornecedores_cnpj UNIQUE (cnpj)
) ENGINE=InnoDB;
CREATE INDEX ix_fornecedores_razao ON fornecedores(razao_social);

CREATE TABLE produtos (
    id_produto    INT AUTO_INCREMENT PRIMARY KEY,
    id_categoria  INT           NOT NULL,
    codigo_barras VARCHAR(20)   NOT NULL,
    nome          VARCHAR(120)  NOT NULL,
    descricao     VARCHAR(255)  NULL,
    unidade       VARCHAR(5)    NOT NULL DEFAULT 'UN',
    preco_custo   DECIMAL(10,2) NOT NULL DEFAULT 0,
    preco_venda   DECIMAL(10,2) NOT NULL,
    ativo         TINYINT(1)    NOT NULL DEFAULT 1,
    criado_em     DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT uq_produtos_codigo UNIQUE (codigo_barras),
    CONSTRAINT fk_produtos_categoria FOREIGN KEY (id_categoria) REFERENCES categorias(id_categoria),
    CONSTRAINT ck_produtos_precos CHECK (preco_custo >= 0 AND preco_venda >= 0)
) ENGINE=InnoDB;
CREATE INDEX ix_produtos_nome ON produtos(nome);

-- N:N  Produto <-> Fornecedor (um produto pode ser comprado de vários fornecedores)
CREATE TABLE produto_fornecedor (
    id_produto          INT NOT NULL,
    id_fornecedor       INT NOT NULL,
    codigo_fornecedor   VARCHAR(30)   NULL,     -- código do item no catálogo do fornecedor
    preco_custo         DECIMAL(10,2) NOT NULL DEFAULT 0,
    prazo_entrega_dias  INT           NOT NULL DEFAULT 7,
    PRIMARY KEY (id_produto, id_fornecedor),
    CONSTRAINT fk_pf_produto    FOREIGN KEY (id_produto)    REFERENCES produtos(id_produto)       ON DELETE CASCADE,
    CONSTRAINT fk_pf_fornecedor FOREIGN KEY (id_fornecedor) REFERENCES fornecedores(id_fornecedor) ON DELETE CASCADE,
    CONSTRAINT ck_pf_valores CHECK (preco_custo >= 0 AND prazo_entrega_dias >= 0)
) ENGINE=InnoDB;

-- =====================================================================
-- 3. ESTOQUE
-- =====================================================================

-- Estoque: relação 1:1 com produto. Separado do cadastro porque é um
-- dado volátil (atualizado a cada venda/compra) e permite evolução
-- futura para múltiplos depósitos sem alterar a tabela de produtos.
CREATE TABLE estoque (
    id_produto      INT         NOT NULL PRIMARY KEY,
    quantidade      INT         NOT NULL DEFAULT 0,
    estoque_minimo  INT         NOT NULL DEFAULT 5,
    localizacao     VARCHAR(30) NULL,
    atualizado_em   DATETIME    NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    CONSTRAINT fk_estoque_produto FOREIGN KEY (id_produto) REFERENCES produtos(id_produto) ON DELETE CASCADE,
    CONSTRAINT ck_estoque_qtd CHECK (quantidade >= 0 AND estoque_minimo >= 0)
) ENGINE=InnoDB;

-- =====================================================================
-- 4. VENDAS
-- =====================================================================

CREATE TABLE formas_pagamento (
    id_forma_pagamento INT AUTO_INCREMENT PRIMARY KEY,
    descricao          VARCHAR(40) NOT NULL,
    CONSTRAINT uq_formas_pagamento UNIQUE (descricao)
) ENGINE=InnoDB;

CREATE TABLE vendas (
    id_venda            INT AUTO_INCREMENT PRIMARY KEY,
    id_cliente          INT           NULL,          -- venda de balcão pode não ter cliente
    id_usuario          INT           NOT NULL,      -- vendedor responsável
    id_forma_pagamento  INT           NOT NULL,
    data_venda          DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    subtotal            DECIMAL(12,2) NOT NULL DEFAULT 0,
    desconto            DECIMAL(12,2) NOT NULL DEFAULT 0,
    total               DECIMAL(12,2) NOT NULL DEFAULT 0,
    status              VARCHAR(10)   NOT NULL DEFAULT 'CONCLUIDA',
    observacao          VARCHAR(255)  NULL,
    CONSTRAINT fk_vendas_cliente FOREIGN KEY (id_cliente)         REFERENCES clientes(id_cliente),
    CONSTRAINT fk_vendas_usuario FOREIGN KEY (id_usuario)         REFERENCES usuarios(id_usuario),
    CONSTRAINT fk_vendas_forma   FOREIGN KEY (id_forma_pagamento) REFERENCES formas_pagamento(id_forma_pagamento),
    CONSTRAINT ck_vendas_status  CHECK (status IN ('CONCLUIDA','CANCELADA')),
    CONSTRAINT ck_vendas_valores CHECK (subtotal >= 0 AND desconto >= 0 AND total >= 0)
) ENGINE=InnoDB;
CREATE INDEX ix_vendas_data ON vendas(data_venda);

-- =====================================================================
-- 5. PROMOÇÕES
-- =====================================================================

CREATE TABLE promocoes (
    id_promocao          INT AUTO_INCREMENT PRIMARY KEY,
    nome                 VARCHAR(80)  NOT NULL,
    descricao            VARCHAR(255) NULL,
    percentual_desconto  DECIMAL(5,2) NOT NULL,
    data_inicio          DATE         NOT NULL,
    data_fim             DATE         NOT NULL,
    ativo                TINYINT(1)   NOT NULL DEFAULT 1,
    CONSTRAINT ck_promocoes_percentual CHECK (percentual_desconto > 0 AND percentual_desconto <= 90),
    CONSTRAINT ck_promocoes_periodo    CHECK (data_fim >= data_inicio)
) ENGINE=InnoDB;

-- N:N  Promoção <-> Produto
CREATE TABLE promocao_produto (
    id_promocao  INT NOT NULL,
    id_produto   INT NOT NULL,
    PRIMARY KEY (id_promocao, id_produto),
    CONSTRAINT fk_prp_promocao FOREIGN KEY (id_promocao) REFERENCES promocoes(id_promocao) ON DELETE CASCADE,
    CONSTRAINT fk_prp_produto  FOREIGN KEY (id_produto)  REFERENCES produtos(id_produto)   ON DELETE CASCADE
) ENGINE=InnoDB;

-- N:N  Venda <-> Produto (itens da venda)
-- preco_unitario é gravado no momento da venda (histórico): alterações
-- futuras de preço não afetam vendas antigas.
CREATE TABLE itens_venda (
    id_venda           INT           NOT NULL,
    id_produto         INT           NOT NULL,
    id_promocao        INT           NULL,       -- promoção aplicada ao item (se houver)
    quantidade         INT           NOT NULL,
    preco_unitario     DECIMAL(10,2) NOT NULL,
    desconto_unitario  DECIMAL(10,2) NOT NULL DEFAULT 0,
    subtotal           DECIMAL(12,2) NOT NULL,
    PRIMARY KEY (id_venda, id_produto),
    CONSTRAINT fk_iv_venda    FOREIGN KEY (id_venda)    REFERENCES vendas(id_venda) ON DELETE CASCADE,
    CONSTRAINT fk_iv_produto  FOREIGN KEY (id_produto)  REFERENCES produtos(id_produto),
    CONSTRAINT fk_iv_promocao FOREIGN KEY (id_promocao) REFERENCES promocoes(id_promocao) ON DELETE SET NULL,
    CONSTRAINT ck_iv_valores  CHECK (quantidade > 0 AND preco_unitario >= 0 AND desconto_unitario >= 0)
) ENGINE=InnoDB;

-- =====================================================================
-- 6. COMPRAS
-- =====================================================================

CREATE TABLE pedidos_compra (
    id_pedido_compra  INT AUTO_INCREMENT PRIMARY KEY,
    id_fornecedor     INT           NOT NULL,
    id_usuario        INT           NOT NULL,
    data_pedido       DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_recebimento  DATETIME      NULL,
    status            VARCHAR(10)   NOT NULL DEFAULT 'ABERTO',
    valor_total       DECIMAL(12,2) NOT NULL DEFAULT 0,
    observacao        VARCHAR(255)  NULL,
    CONSTRAINT fk_pc_fornecedor FOREIGN KEY (id_fornecedor) REFERENCES fornecedores(id_fornecedor),
    CONSTRAINT fk_pc_usuario    FOREIGN KEY (id_usuario)    REFERENCES usuarios(id_usuario),
    CONSTRAINT ck_pc_status     CHECK (status IN ('ABERTO','RECEBIDO','CANCELADO'))
) ENGINE=InnoDB;

-- N:N  Pedido de Compra <-> Produto
CREATE TABLE itens_pedido_compra (
    id_pedido_compra  INT           NOT NULL,
    id_produto        INT           NOT NULL,
    quantidade        INT           NOT NULL,
    custo_unitario    DECIMAL(10,2) NOT NULL,
    subtotal          DECIMAL(12,2) NOT NULL,
    PRIMARY KEY (id_pedido_compra, id_produto),
    CONSTRAINT fk_ipc_pedido  FOREIGN KEY (id_pedido_compra) REFERENCES pedidos_compra(id_pedido_compra) ON DELETE CASCADE,
    CONSTRAINT fk_ipc_produto FOREIGN KEY (id_produto)       REFERENCES produtos(id_produto),
    CONSTRAINT ck_ipc_valores CHECK (quantidade > 0 AND custo_unitario >= 0)
) ENGINE=InnoDB;

-- Histórico de movimentações de estoque (entrada / saída)
CREATE TABLE movimentacoes_estoque (
    id_movimentacao   INT AUTO_INCREMENT PRIMARY KEY,
    id_produto        INT          NOT NULL,
    id_usuario        INT          NOT NULL,
    tipo              VARCHAR(7)   NOT NULL,          -- ENTRADA / SAIDA
    quantidade        INT          NOT NULL,
    motivo            VARCHAR(150) NOT NULL,
    id_venda          INT          NULL,              -- origem: venda
    id_pedido_compra  INT          NULL,              -- origem: pedido de compra
    data_movimentacao DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_mov_produto FOREIGN KEY (id_produto)       REFERENCES produtos(id_produto),
    CONSTRAINT fk_mov_usuario FOREIGN KEY (id_usuario)       REFERENCES usuarios(id_usuario),
    CONSTRAINT fk_mov_venda   FOREIGN KEY (id_venda)         REFERENCES vendas(id_venda),
    CONSTRAINT fk_mov_pedido  FOREIGN KEY (id_pedido_compra) REFERENCES pedidos_compra(id_pedido_compra),
    CONSTRAINT ck_mov_tipo    CHECK (tipo IN ('ENTRADA','SAIDA')),
    CONSTRAINT ck_mov_qtd     CHECK (quantidade > 0)
) ENGINE=InnoDB;
CREATE INDEX ix_mov_data ON movimentacoes_estoque(data_movimentacao);

-- =====================================================================
-- 7. AUDITORIA
-- =====================================================================

CREATE TABLE auditoria (
    id_auditoria  BIGINT AUTO_INCREMENT PRIMARY KEY,
    id_usuario    INT          NULL,
    acao          VARCHAR(20)  NOT NULL,     -- INSERIR, ALTERAR, EXCLUIR, LOGIN, VENDA...
    tabela        VARCHAR(40)  NOT NULL,
    id_registro   VARCHAR(40)  NULL,
    detalhes      VARCHAR(500) NULL,
    data_hora     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_auditoria_usuario FOREIGN KEY (id_usuario) REFERENCES usuarios(id_usuario) ON DELETE SET NULL
) ENGINE=InnoDB;
CREATE INDEX ix_auditoria_data ON auditoria(data_hora);

-- =====================================================================
-- 8. VIEWS (consultas reutilizadas pela aplicação)
-- =====================================================================

-- Produtos com categoria, estoque e preço promocional vigente
CREATE OR REPLACE VIEW vw_produtos_estoque AS
SELECT  p.id_produto,
        p.codigo_barras,
        p.nome,
        p.id_categoria,
        c.nome                          AS categoria,
        p.unidade,
        p.preco_custo,
        p.preco_venda,
        COALESCE(e.quantidade, 0)       AS quantidade,
        COALESCE(e.estoque_minimo, 0)   AS estoque_minimo,
        e.localizacao,
        p.ativo,
        (COALESCE(e.quantidade,0) <= COALESCE(e.estoque_minimo,0)) AS estoque_baixo
FROM produtos p
JOIN categorias c   ON c.id_categoria = p.id_categoria
LEFT JOIN estoque e ON e.id_produto   = p.id_produto;

-- Produtos com estoque igual ou abaixo do mínimo
CREATE OR REPLACE VIEW vw_estoque_baixo AS
SELECT * FROM vw_produtos_estoque
WHERE ativo = 1 AND quantidade <= estoque_minimo;

-- Resumo das vendas (para histórico e relatórios)
CREATE OR REPLACE VIEW vw_vendas_resumo AS
SELECT  v.id_venda,
        v.data_venda,
        COALESCE(c.nome, 'Consumidor final') AS cliente,
        u.nome                                AS vendedor,
        f.descricao                           AS forma_pagamento,
        (SELECT SUM(i.quantidade) FROM itens_venda i WHERE i.id_venda = v.id_venda) AS qtd_itens,
        v.subtotal,
        v.desconto,
        v.total,
        v.status
FROM vendas v
LEFT JOIN clientes c       ON c.id_cliente         = v.id_cliente
JOIN usuarios u            ON u.id_usuario         = v.id_usuario
JOIN formas_pagamento f    ON f.id_forma_pagamento = v.id_forma_pagamento;

-- =====================================================================
-- 9. MASSA DE DADOS PARA DEMONSTRAÇÃO
-- =====================================================================

INSERT INTO perfis (nome, descricao) VALUES
 ('Administrador', 'Acesso total ao sistema'),
 ('Gerente',       'Gestão de cadastros, estoque, compras e relatórios'),
 ('Vendedor',      'Registro de vendas e consultas');

INSERT INTO permissoes (codigo, descricao) VALUES
 ('CLIENTES',      'Cadastro de clientes'),
 ('PRODUTOS',      'Cadastro de produtos'),
 ('CATEGORIAS',    'Cadastro de categorias'),
 ('FORNECEDORES',  'Cadastro de fornecedores'),
 ('USUARIOS',      'Cadastro de usuários e perfis'),
 ('ESTOQUE',       'Controle e movimentação de estoque'),
 ('VENDAS',        'Registro de vendas (PDV)'),
 ('HISTORICO',     'Histórico de vendas'),
 ('RELATORIOS',    'Relatórios de vendas'),
 ('PROMOCOES',     'Cadastro de promoções'),
 ('COMPRAS',       'Pedidos de compra'),
 ('AUDITORIA',     'Consulta de auditoria');

-- Administrador: todas as permissões
INSERT INTO perfil_permissao (id_perfil, id_permissao)
SELECT 1, id_permissao FROM permissoes;
-- Gerente: tudo, exceto usuários e auditoria
INSERT INTO perfil_permissao (id_perfil, id_permissao)
SELECT 2, id_permissao FROM permissoes WHERE codigo NOT IN ('USUARIOS','AUDITORIA');
-- Vendedor: vendas, clientes, histórico e consulta de estoque
INSERT INTO perfil_permissao (id_perfil, id_permissao)
SELECT 3, id_permissao FROM permissoes WHERE codigo IN ('VENDAS','CLIENTES','HISTORICO','ESTOQUE');

-- Senhas: SHA-256(salt + senha). A aplicação usa o mesmo algoritmo.
INSERT INTO usuarios (id_perfil, nome, login, senha_salt, senha_hash, email) VALUES
 (1, 'Administrador do Sistema', 'admin',    'a1b2c3d4e5f6a7b8c9d0e1f2a3b4c5d6', SHA2(CONCAT('a1b2c3d4e5f6a7b8c9d0e1f2a3b4c5d6','admin123'),256),    'admin@papelaria.com'),
 (2, 'Henrique Oliveira Aliaga', 'gerente',  'f0e1d2c3b4a5968778695a4b3c2d1e0f', SHA2(CONCAT('f0e1d2c3b4a5968778695a4b3c2d1e0f','gerente123'),256),  'gerente@papelaria.com'),
 (3, 'Allan Micael Bonotte',     'vendedor', '0123456789abcdef0123456789abcdef', SHA2(CONCAT('0123456789abcdef0123456789abcdef','vendedor123'),256), 'vendas@papelaria.com');

INSERT INTO formas_pagamento (descricao) VALUES
 ('Dinheiro'), ('Cartão de Débito'), ('Cartão de Crédito'), ('PIX');

INSERT INTO categorias (nome, descricao) VALUES
 ('Cadernos',             'Cadernos, agendas e blocos'),
 ('Escrita',              'Canetas, lápis, lapiseiras e marcadores'),
 ('Material Escolar',     'Mochilas, estojos, réguas, borrachas, colas'),
 ('Escritório',           'Grampeadores, pastas, clipes, etiquetas'),
 ('Informática',          'Pen drives, mouses, teclados, cabos'),
 ('Impressão',            'Impressoras, cartuchos, toners e papéis'),
 ('Livros',               'Livros didáticos e literatura'),
 ('Artes',                'Tintas, pincéis, papéis especiais');

INSERT INTO fornecedores (razao_social, nome_fantasia, cnpj, email, telefone, contato, cidade, uf) VALUES
 ('Tilibra Produtos de Papelaria Ltda',  'Tilibra',      '44.990.901/0001-43', 'vendas@tilibra.com.br',  '(14) 3235-4000', 'Marcos',   'Bauru',          'SP'),
 ('BIC Amazônia S.A.',                   'BIC',          '04.335.535/0001-74', 'comercial@bic.com.br',   '(92) 2121-3000', 'Fernanda', 'Manaus',         'AM'),
 ('Faber-Castell S.A.',                  'Faber-Castell','61.106.737/0001-88', 'pedidos@faber.com.br',   '(16) 3362-1000', 'Ricardo',  'São Carlos',     'SP'),
 ('Distribuidora InfoTech Ltda',         'InfoTech',     '12.345.678/0001-95', 'contato@infotech.com',   '(11) 4002-8922', 'Juliana',  'São Paulo',      'SP'),
 ('Editora Saber Ltda',                  'Saber',        '98.765.432/0001-98', 'livros@saber.com.br',    '(21) 3555-1200', 'Paulo',    'Rio de Janeiro', 'RJ'),
 ('Chamex Papéis Ltda',                  'Chamex',       '33.111.222/0001-30', 'vendas@chamex.com.br',   '(19) 3777-8000', 'Sandra',   'Campinas',       'SP');

INSERT INTO produtos (id_categoria, codigo_barras, nome, descricao, unidade, preco_custo, preco_venda) VALUES
 (1, '7891040000011', 'Caderno Universitário 10 Matérias',  '200 folhas, capa dura',                 'UN', 14.50, 29.90),
 (1, '7891040000028', 'Caderno Brochura 96 Folhas',         'Capa flexível, pautado',                'UN',  4.20,  8.90),
 (1, '7891040000035', 'Agenda 2027 Executiva',              'Uma página por dia',                    'UN', 18.00, 39.90),
 (1, '7891040000042', 'Bloco de Anotações Adesivo',         'Post-it 76x76mm, 100 folhas',           'UN',  3.10,  6.90),
 (2, '7891360000013', 'Caneta Esferográfica Azul',          'Ponta média 1.0mm',                     'UN',  0.85,  2.50),
 (2, '7891360000020', 'Caneta Esferográfica Preta',         'Ponta média 1.0mm',                     'UN',  0.85,  2.50),
 (2, '7891360000037', 'Lápis Grafite HB',                   'Corpo sextavado',                       'UN',  0.60,  1.80),
 (2, '7891360000044', 'Marca-texto Amarelo',                'Ponta chanfrada',                       'UN',  1.90,  4.90),
 (2, '7891360000051', 'Lapiseira 0.7mm',                    'Com borracha',                          'UN',  4.50, 12.90),
 (3, '7891360000068', 'Borracha Branca',                    'Atóxica',                               'UN',  0.70,  2.00),
 (3, '7891360000075', 'Régua 30cm Cristal',                 'Acrílico',                              'UN',  1.50,  4.50),
 (3, '7891360000082', 'Cola Bastão 40g',                    'Lavável',                               'UN',  3.20,  7.90),
 (3, '7891360000099', 'Estojo Escolar Duplo',               'Com zíper',                             'UN', 12.00, 27.90),
 (3, '7891360000105', 'Mochila Escolar Grande',             'Com compartimento para notebook',       'UN', 55.00,119.90),
 (4, '7891500000017', 'Grampeador de Mesa 26/6',            'Capacidade 25 folhas',                  'UN', 15.00, 34.90),
 (4, '7891500000024', 'Clipes Galvanizados 2/0 (100un)',    'Caixa com 100 unidades',                'CX',  2.10,  5.50),
 (4, '7891500000031', 'Pasta Suspensa Kraft',               'Com visor e etiqueta',                  'UN',  1.80,  4.20),
 (4, '7891500000048', 'Etiqueta Adesiva A4 (100 folhas)',   'Para impressora laser/jato',            'PCT',22.00, 49.90),
 (5, '7896000000012', 'Pen Drive 32GB USB 3.0',             'Alta velocidade',                       'UN', 19.00, 44.90),
 (5, '7896000000029', 'Mouse Óptico USB',                   '1200 DPI',                              'UN', 12.00, 29.90),
 (5, '7896000000036', 'Teclado USB ABNT2',                  'Teclas silenciosas',                    'UN', 35.00, 79.90),
 (5, '7896000000043', 'Cabo HDMI 2m',                       'Versão 2.0',                            'UN',  9.00, 24.90),
 (6, '7896100000019', 'Impressora Multifuncional Jato de Tinta', 'Wi-Fi, imprime/copia/digitaliza',  'UN',420.00,799.00),
 (6, '7896100000026', 'Cartucho de Tinta Preto 664',        'Rendimento 250 páginas',                'UN', 32.00, 64.90),
 (6, '7896100000033', 'Cartucho de Tinta Colorido 664',     'Rendimento 200 páginas',                'UN', 35.00, 69.90),
 (6, '7896100000040', 'Papel Sulfite A4 (500 folhas)',      '75g/m²',                                'PCT',19.50, 32.90),
 (6, '7896100000057', 'Toner Laser Preto 85A',              'Compatível',                            'UN', 45.00, 99.90),
 (7, '9788500000011', 'Dicionário Escolar Português',       'Nova ortografia',                       'UN', 22.00, 45.90),
 (7, '9788500000028', 'Livro Dom Casmurro',                 'Machado de Assis',                      'UN', 12.00, 29.90),
 (7, '9788500000035', 'Atlas Geográfico Escolar',           'Edição atualizada',                     'UN', 30.00, 64.90),
 (8, '7891360000112', 'Lápis de Cor 24 Cores',              'Ecolápis',                              'CX', 14.00, 32.90),
 (8, '7891360000129', 'Tinta Guache 6 Cores',               '15ml cada',                             'CX',  6.00, 13.90),
 (8, '7891360000136', 'Pincel Chato nº 8',                  'Cerdas sintéticas',                     'UN',  2.50,  6.50),
 (8, '7891040000059', 'Papel Canson A4 (20 folhas)',        '140g/m²',                               'PCT', 7.50, 16.90);

-- Fornecedores x Produtos (N:N)
INSERT INTO produto_fornecedor (id_produto, id_fornecedor, codigo_fornecedor, preco_custo, prazo_entrega_dias) VALUES
 (1,1,'TIL-C10M',14.50,7),(2,1,'TIL-B96',4.20,7),(3,1,'TIL-AG27',18.00,10),(4,1,'TIL-POST',3.10,7),(34,1,'TIL-CANS',7.50,7),
 (5,2,'BIC-AZ',0.85,5),(6,2,'BIC-PT',0.85,5),(8,2,'BIC-MT',1.95,5),(9,2,'BIC-LAP7',4.60,5),
 (5,3,'FC-ESF-AZ',0.90,6),(7,3,'FC-HB',0.60,6),(8,3,'FC-MTA',1.90,6),(9,3,'FC-L07',4.50,6),(10,3,'FC-BOR',0.70,6),
 (11,3,'FC-REG30',1.50,6),(12,3,'FC-COLA',3.20,6),(13,3,'FC-EST',12.00,8),(31,3,'FC-LC24',14.00,6),(32,3,'FC-GUA6',6.00,6),(33,3,'FC-PIN8',2.50,6),
 (14,4,'IT-MOCH',55.00,10),(15,4,'IT-GRAMP',15.00,10),(16,4,'IT-CLIP',2.10,7),(17,4,'IT-PASTA',1.80,7),(18,4,'IT-ETQ',22.00,7),
 (19,4,'IT-PD32',19.00,4),(20,4,'IT-MOUSE',12.00,4),(21,4,'IT-TEC',35.00,4),(22,4,'IT-HDMI',9.00,4),
 (23,4,'IT-IMPR',420.00,12),(24,4,'IT-C664P',32.00,5),(25,4,'IT-C664C',35.00,5),(27,4,'IT-T85A',45.00,5),
 (26,6,'CH-A4-500',19.50,3),(24,6,'CH-C664P',33.00,6),(34,6,'CH-CANS',7.80,5),
 (28,5,'SAB-DIC',22.00,15),(29,5,'SAB-DOMC',12.00,15),(30,5,'SAB-ATLAS',30.00,15);

-- Estoque inicial (alguns itens propositalmente baixos para demonstrar o alerta)
INSERT INTO estoque (id_produto, quantidade, estoque_minimo, localizacao) VALUES
 (1, 60,10,'A1-01'),(2,120,20,'A1-02'),(3, 25, 5,'A1-03'),(4, 80,15,'A1-04'),
 (5,400,50,'B1-01'),(6,350,50,'B1-02'),(7,300,40,'B1-03'),(8,150,20,'B1-04'),(9, 18,10,'B1-05'),
 (10,250,30,'B2-01'),(11,90,15,'B2-02'),(12,110,20,'B2-03'),(13,30,8,'B2-04'),(14,12,5,'B2-05'),
 (15,20, 5,'C1-01'),(16,70,10,'C1-02'),(17,100,20,'C1-03'),(18, 8, 8,'C1-04'),
 (19,35, 8,'D1-01'),(20,28, 6,'D1-02'),(21,10,10,'D1-03'),(22,25, 5,'D1-04'),
 (23, 5, 2,'D2-01'),(24,20,10,'D2-02'),(25,18,10,'D2-03'),(26,90,25,'D2-04'),(27, 7, 6,'D2-05'),
 (28,20, 5,'E1-01'),(29,15, 4,'E1-02'),(30, 6, 6,'E1-03'),
 (31,45,10,'F1-01'),(32,40,10,'F1-02'),(33,60,10,'F1-03'),(34,30, 8,'F1-04');

-- Movimentação de entrada referente ao estoque inicial
INSERT INTO movimentacoes_estoque (id_produto, id_usuario, tipo, quantidade, motivo, data_movimentacao)
SELECT id_produto, 1, 'ENTRADA', quantidade, 'Estoque inicial (implantação)', DATE_SUB(NOW(), INTERVAL 60 DAY)
FROM estoque;

INSERT INTO clientes (tipo_pessoa, nome, cpf_cnpj, email, telefone, logradouro, numero, bairro, cidade, uf, cep) VALUES
 ('F','Ana Beatriz Souza',        '123.456.789-09', 'ana.souza@email.com',     '(11) 98765-4321', 'Rua das Flores',        '120', 'Centro',        'São Paulo',     'SP', '01001-000'),
 ('F','Bruno Carvalho Lima',      '234.567.890-92', 'bruno.lima@email.com',    '(11) 97654-3210', 'Av. Paulista',          '1500','Bela Vista',    'São Paulo',     'SP', '01310-100'),
 ('F','Carla Mendes Rocha',       '345.678.901-75', 'carla.rocha@email.com',   '(19) 99876-5432', 'Rua Barão de Jaguara',  '45',  'Centro',        'Campinas',      'SP', '13015-000'),
 ('F','Daniel Ferreira Alves',    '456.789.012-49', 'daniel.alves@email.com',  '(21) 98877-6655', 'Rua do Catete',         '300', 'Catete',        'Rio de Janeiro','RJ', '22220-000'),
 ('F','Eduarda Martins Costa',    '567.890.123-03', 'eduarda.costa@email.com', '(31) 99112-3344', 'Av. Afonso Pena',       '890', 'Centro',        'Belo Horizonte','MG', '30130-000'),
 ('F','Felipe Gomes Ribeiro',     '678.901.234-69', 'felipe.ribeiro@email.com','(11) 96543-2109', 'Rua Augusta',           '2100','Consolação',    'São Paulo',     'SP', '01412-000'),
 ('F','Gabriela Nunes Pereira',   '789.012.345-05', 'gabi.nunes@email.com',    '(41) 98456-7788', 'Rua XV de Novembro',    '77',  'Centro',        'Curitiba',      'PR', '80020-310'),
 ('F','Heitor Santos Barbosa',    '890.123.456-42', 'heitor.santos@email.com', '(11) 95432-1098', 'Rua Vergueiro',         '980', 'Liberdade',     'São Paulo',     'SP', '01504-000'),
 ('J','Colégio Novo Saber Ltda',  '11.222.333/0001-81', 'compras@novosaber.edu.br', '(11) 3333-4444', 'Rua da Escola',     '10',  'Vila Mariana',  'São Paulo',     'SP', '04101-000'),
 ('J','Escritório Contábil Alfa', '22.333.444/0001-81', 'adm@contabilalfa.com.br',  '(11) 3222-1100', 'Av. Brigadeiro Faria Lima','3000','Itaim Bibi','São Paulo','SP', '01452-000'),
 ('F','Isabela Duarte Moreira',   '901.234.567-70', 'isabela.moreira@email.com','(48) 99988-7766', 'Rua Felipe Schmidt',   '55',  'Centro',        'Florianópolis', 'SC', '88010-000'),
 ('F','João Pedro Cardoso',       '012.345.678-90', 'joao.cardoso@email.com',  '(11) 94321-0987', 'Rua Teodoro Sampaio',   '1200','Pinheiros',     'São Paulo',     'SP', '05405-000');

-- Promoções (uma vigente, uma futura e uma encerrada)
INSERT INTO promocoes (nome, descricao, percentual_desconto, data_inicio, data_fim, ativo) VALUES
 ('Volta às Aulas',        'Desconto em cadernos e material escolar', 15.00, DATE_SUB(CURDATE(), INTERVAL 10 DAY), DATE_ADD(CURDATE(), INTERVAL 30 DAY), 1),
 ('Semana da Informática', 'Periféricos com desconto',               10.00, DATE_ADD(CURDATE(), INTERVAL 15 DAY), DATE_ADD(CURDATE(), INTERVAL 22 DAY), 1),
 ('Black Friday Papelaria','Promoção encerrada',                     20.00, DATE_SUB(CURDATE(), INTERVAL 40 DAY), DATE_SUB(CURDATE(), INTERVAL 33 DAY), 0);

INSERT INTO promocao_produto (id_promocao, id_produto) VALUES
 (1,1),(1,2),(1,13),(1,14),(1,31),
 (2,19),(2,20),(2,21),(2,22),
 (3,23),(3,24),(3,25);

-- ---------------------------------------------------------------------
-- Vendas de demonstração distribuídas nos últimos 30 dias.
-- Os itens são informados em uma tabela temporária e os preços são
-- obtidos do cadastro de produtos, garantindo totais consistentes.
-- ---------------------------------------------------------------------
INSERT INTO vendas (id_venda, id_cliente, id_usuario, id_forma_pagamento, data_venda, status) VALUES
 ( 1, 1,    3, 4, DATE_SUB(NOW(), INTERVAL 29 DAY), 'CONCLUIDA'),
 ( 2, NULL, 3, 1, DATE_SUB(NOW(), INTERVAL 28 DAY), 'CONCLUIDA'),
 ( 3, 9,    2, 3, DATE_SUB(NOW(), INTERVAL 27 DAY), 'CONCLUIDA'),
 ( 4, 2,    3, 2, DATE_SUB(NOW(), INTERVAL 25 DAY), 'CONCLUIDA'),
 ( 5, NULL, 3, 4, DATE_SUB(NOW(), INTERVAL 24 DAY), 'CONCLUIDA'),
 ( 6, 10,   2, 3, DATE_SUB(NOW(), INTERVAL 22 DAY), 'CONCLUIDA'),
 ( 7, 3,    3, 4, DATE_SUB(NOW(), INTERVAL 21 DAY), 'CONCLUIDA'),
 ( 8, 4,    3, 1, DATE_SUB(NOW(), INTERVAL 19 DAY), 'CONCLUIDA'),
 ( 9, NULL, 3, 2, DATE_SUB(NOW(), INTERVAL 18 DAY), 'CONCLUIDA'),
 (10, 5,    3, 4, DATE_SUB(NOW(), INTERVAL 16 DAY), 'CONCLUIDA'),
 (11, 6,    2, 3, DATE_SUB(NOW(), INTERVAL 15 DAY), 'CONCLUIDA'),
 (12, 9,    2, 3, DATE_SUB(NOW(), INTERVAL 13 DAY), 'CONCLUIDA'),
 (13, NULL, 3, 1, DATE_SUB(NOW(), INTERVAL 12 DAY), 'CONCLUIDA'),
 (14, 7,    3, 4, DATE_SUB(NOW(), INTERVAL 10 DAY), 'CONCLUIDA'),
 (15, 8,    3, 2, DATE_SUB(NOW(), INTERVAL  9 DAY), 'CONCLUIDA'),
 (16, 11,   3, 4, DATE_SUB(NOW(), INTERVAL  7 DAY), 'CONCLUIDA'),
 (17, NULL, 3, 1, DATE_SUB(NOW(), INTERVAL  6 DAY), 'CONCLUIDA'),
 (18, 12,   2, 3, DATE_SUB(NOW(), INTERVAL  5 DAY), 'CONCLUIDA'),
 (19, 1,    3, 4, DATE_SUB(NOW(), INTERVAL  4 DAY), 'CONCLUIDA'),
 (20, 10,   2, 3, DATE_SUB(NOW(), INTERVAL  3 DAY), 'CONCLUIDA'),
 (21, NULL, 3, 2, DATE_SUB(NOW(), INTERVAL  2 DAY), 'CONCLUIDA'),
 (22, 2,    3, 4, DATE_SUB(NOW(), INTERVAL  1 DAY), 'CONCLUIDA'),
 (23, 3,    3, 1, DATE_SUB(NOW(), INTERVAL  1 DAY), 'CONCLUIDA'),
 (24, NULL, 3, 4, NOW(),                            'CONCLUIDA'),
 (25, 6,    3, 3, DATE_SUB(NOW(), INTERVAL 20 DAY), 'CANCELADA');

CREATE TEMPORARY TABLE tmp_itens (id_venda INT, id_produto INT, quantidade INT, id_promocao INT NULL);
INSERT INTO tmp_itens VALUES
 (1,1,2,NULL),(1,5,5,NULL),(1,10,2,NULL),
 (2,26,1,NULL),(2,6,3,NULL),
 (3,26,10,NULL),(3,5,50,NULL),(3,7,40,NULL),(3,12,20,NULL),
 (4,19,1,NULL),(4,20,1,NULL),
 (5,2,4,NULL),(5,8,2,NULL),
 (6,18,2,NULL),(6,17,30,NULL),(6,15,1,NULL),
 (7,31,1,NULL),(7,32,1,NULL),(7,33,3,NULL),
 (8,29,1,NULL),(8,28,1,NULL),
 (9,24,2,NULL),(9,25,1,NULL),
 (10,23,1,NULL),(10,26,2,NULL),
 (11,21,1,NULL),(11,22,2,NULL),
 (12,1,30,1),(12,13,15,1),(12,11,30,NULL),
 (13,4,3,NULL),(13,9,2,NULL),
 (14,14,1,1),(14,13,1,1),
 (15,3,1,NULL),(15,16,2,NULL),
 (16,1,1,1),(16,2,3,1),(16,5,4,NULL),
 (17,34,2,NULL),(17,33,2,NULL),
 (18,27,2,NULL),(18,26,3,NULL),
 (19,31,2,1),(19,10,3,NULL),
 (20,26,8,NULL),(20,24,4,NULL),(20,17,20,NULL),
 (21,19,2,NULL),
 (22,30,1,NULL),(22,28,1,NULL),
 (23,6,10,NULL),(23,7,10,NULL),
 (24,1,2,1),(24,8,4,NULL),(24,12,2,NULL),
 (25,21,1,NULL);

-- Itens: preço do cadastro; desconto unitário quando há promoção
INSERT INTO itens_venda (id_venda, id_produto, id_promocao, quantidade, preco_unitario, desconto_unitario, subtotal)
SELECT t.id_venda, t.id_produto, t.id_promocao, t.quantidade, p.preco_venda,
       ROUND(COALESCE(pr.percentual_desconto,0) * p.preco_venda / 100, 2),
       t.quantidade * (p.preco_venda - ROUND(COALESCE(pr.percentual_desconto,0) * p.preco_venda / 100, 2))
FROM tmp_itens t
JOIN produtos p        ON p.id_produto   = t.id_produto
LEFT JOIN promocoes pr ON pr.id_promocao = t.id_promocao;

DROP TEMPORARY TABLE tmp_itens;

-- Totais das vendas calculados a partir dos itens
UPDATE vendas v
JOIN (SELECT id_venda,
             SUM(quantidade * preco_unitario)    AS bruto,
             SUM(quantidade * desconto_unitario) AS descontos,
             SUM(subtotal)                       AS liquido
      FROM itens_venda GROUP BY id_venda) i ON i.id_venda = v.id_venda
SET v.subtotal = i.bruto, v.desconto = i.descontos, v.total = i.liquido;

-- Saídas de estoque das vendas concluídas
INSERT INTO movimentacoes_estoque (id_produto, id_usuario, tipo, quantidade, motivo, id_venda, data_movimentacao)
SELECT i.id_produto, v.id_usuario, 'SAIDA', i.quantidade, CONCAT('Venda nº ', v.id_venda), v.id_venda, v.data_venda
FROM itens_venda i JOIN vendas v ON v.id_venda = i.id_venda
WHERE v.status = 'CONCLUIDA';

UPDATE estoque e
JOIN (SELECT i.id_produto, SUM(i.quantidade) AS qtd
      FROM itens_venda i JOIN vendas v ON v.id_venda = i.id_venda
      WHERE v.status = 'CONCLUIDA'
      GROUP BY i.id_produto) s ON s.id_produto = e.id_produto
SET e.quantidade = e.quantidade - s.qtd;

-- Venda 25 foi cancelada: a saída e o estorno ficam registrados no histórico
INSERT INTO movimentacoes_estoque (id_produto, id_usuario, tipo, quantidade, motivo, id_venda, data_movimentacao) VALUES
 (21, 3, 'SAIDA',   1, 'Venda nº 25',                  25, DATE_SUB(NOW(), INTERVAL 20 DAY)),
 (21, 2, 'ENTRADA', 1, 'Estorno - cancelamento venda nº 25', 25, DATE_SUB(NOW(), INTERVAL 20 DAY));

-- ---------------------------------------------------------------------
-- Pedidos de compra
-- ---------------------------------------------------------------------
INSERT INTO pedidos_compra (id_pedido_compra, id_fornecedor, id_usuario, data_pedido, data_recebimento, status, observacao) VALUES
 (1, 3, 2, DATE_SUB(NOW(), INTERVAL 20 DAY), DATE_SUB(NOW(), INTERVAL 14 DAY), 'RECEBIDO', 'Reposição de escrita'),
 (2, 4, 2, DATE_SUB(NOW(), INTERVAL 8 DAY),  DATE_SUB(NOW(), INTERVAL 4 DAY),  'RECEBIDO', 'Reposição de cartuchos'),
 (3, 1, 2, DATE_SUB(NOW(), INTERVAL 2 DAY),  NULL,                             'ABERTO',   'Cadernos para volta às aulas'),
 (4, 5, 2, DATE_SUB(NOW(), INTERVAL 1 DAY),  NULL,                             'ABERTO',   'Livros paradidáticos');

INSERT INTO itens_pedido_compra (id_pedido_compra, id_produto, quantidade, custo_unitario, subtotal) VALUES
 (1, 5, 200, 0.90, 180.00),(1, 7, 150, 0.60, 90.00),(1, 9, 10, 4.50, 45.00),
 (2, 24, 10, 32.00, 320.00),(2, 25, 5, 35.00, 175.00),
 (3, 1, 50, 14.50, 725.00),(3, 2, 100, 4.20, 420.00),
 (4, 29, 10, 12.00, 120.00),(4, 30, 5, 30.00, 150.00);

UPDATE pedidos_compra pc
JOIN (SELECT id_pedido_compra, SUM(subtotal) AS total FROM itens_pedido_compra GROUP BY id_pedido_compra) i
  ON i.id_pedido_compra = pc.id_pedido_compra
SET pc.valor_total = i.total;

-- Entradas no estoque dos pedidos recebidos
INSERT INTO movimentacoes_estoque (id_produto, id_usuario, tipo, quantidade, motivo, id_pedido_compra, data_movimentacao)
SELECT i.id_produto, pc.id_usuario, 'ENTRADA', i.quantidade, CONCAT('Recebimento pedido de compra nº ', pc.id_pedido_compra),
       pc.id_pedido_compra, pc.data_recebimento
FROM itens_pedido_compra i JOIN pedidos_compra pc ON pc.id_pedido_compra = i.id_pedido_compra
WHERE pc.status = 'RECEBIDO';

UPDATE estoque e
JOIN (SELECT i.id_produto, SUM(i.quantidade) AS qtd
      FROM itens_pedido_compra i JOIN pedidos_compra pc ON pc.id_pedido_compra = i.id_pedido_compra
      WHERE pc.status = 'RECEBIDO' GROUP BY i.id_produto) s ON s.id_produto = e.id_produto
SET e.quantidade = e.quantidade + s.qtd;

-- Registros de auditoria iniciais
INSERT INTO auditoria (id_usuario, acao, tabela, id_registro, detalhes, data_hora) VALUES
 (1, 'INSERIR', 'sistema', NULL, 'Implantação do sistema e carga inicial de dados', DATE_SUB(NOW(), INTERVAL 60 DAY)),
 (2, 'CANCELAR','vendas',  '25', 'Venda cancelada a pedido do cliente',             DATE_SUB(NOW(), INTERVAL 20 DAY)),
 (2, 'RECEBER', 'pedidos_compra', '1', 'Pedido recebido e estoque atualizado',       DATE_SUB(NOW(), INTERVAL 14 DAY)),
 (2, 'RECEBER', 'pedidos_compra', '2', 'Pedido recebido e estoque atualizado',       DATE_SUB(NOW(), INTERVAL 4 DAY));

-- Fim do script
