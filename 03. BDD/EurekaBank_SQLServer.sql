/*==============================================================*/
/* DBMS name:      Microsoft SQL Server 2012                    */
/* Created on:     2/11/2026 20:34:08                           */
/*==============================================================*/

-- drop database EurekaBank;
-- create database EurekaBank;

if exists (select 1
   from sys.sysreferences r join sys.sysobjects o on (o.id = r.constid and o.type = 'F')
   where r.fkeyid = object_id('CUENTAS') and o.name = 'FK_CUENTAS_RELATIONS_USUARIOS')
alter table CUENTAS
   drop constraint FK_CUENTAS_RELATIONS_USUARIOS
go

if exists (select 1
   from sys.sysreferences r join sys.sysobjects o on (o.id = r.constid and o.type = 'F')
   where r.fkeyid = object_id('MOVIMIENTOS') and o.name = 'FK_MOVIMIEN_RELATIONS_USUARIOS')
alter table MOVIMIENTOS
   drop constraint FK_MOVIMIEN_RELATIONS_USUARIOS
go

if exists (select 1
   from sys.sysreferences r join sys.sysobjects o on (o.id = r.constid and o.type = 'F')
   where r.fkeyid = object_id('MOVIMIENTOS') and o.name = 'FK_MOVIMIEN_RELATIONS_CUENTAS')
alter table MOVIMIENTOS
   drop constraint FK_MOVIMIEN_RELATIONS_CUENTAS
go

if exists (select 1
   from sys.sysreferences r join sys.sysobjects o on (o.id = r.constid and o.type = 'F')
   where r.fkeyid = object_id('MOVIMIENTOS') and o.name = 'FK_MOVIMIEN_RELATIONS_MOVIMIEN')
alter table MOVIMIENTOS
   drop constraint FK_MOVIMIEN_RELATIONS_MOVIMIEN
go

if exists (select 1
   from sys.sysreferences r join sys.sysobjects o on (o.id = r.constid and o.type = 'F')
   where r.fkeyid = object_id('PERFILES') and o.name = 'FK_PERFILES_RELATIONS_USUARIOS')
alter table PERFILES
   drop constraint FK_PERFILES_RELATIONS_USUARIOS
go

if exists (select 1
   from sys.sysreferences r join sys.sysobjects o on (o.id = r.constid and o.type = 'F')
   where r.fkeyid = object_id('USUARIOS') and o.name = 'FK_USUARIOS_RELATIONS_USUARIO_')
alter table USUARIOS
   drop constraint FK_USUARIOS_RELATIONS_USUARIO_
go

if exists (select 1
            from  sysobjects
           where  id = object_id('CUENTAS')
            and   type = 'U')
   drop table CUENTAS
go

if exists (select 1
            from  sysobjects
           where  id = object_id('MOVIMIENTOS')
            and   type = 'U')
   drop table MOVIMIENTOS
go

if exists (select 1
            from  sysobjects
           where  id = object_id('MOVIMIENTO_TIPOS')
            and   type = 'U')
   drop table MOVIMIENTO_TIPOS
go

if exists (select 1
            from  sysobjects
           where  id = object_id('PERFILES')
            and   type = 'U')
   drop table PERFILES
go

if exists (select 1
            from  sysobjects
           where  id = object_id('USUARIOS')
            and   type = 'U')
   drop table USUARIOS
go

if exists (select 1
            from  sysobjects
           where  id = object_id('USUARIO_TIPOS')
            and   type = 'U')
   drop table USUARIO_TIPOS
go

/*==============================================================*/
/* Table: CUENTAS                                               */
/*==============================================================*/
create table CUENTAS (
   ID_CUENTA            varchar(30)          not null,
   ID_EMPLEADO_CREADOR  int                  null,
   FECHA_CREACION_CUENTA datetime             null,
   SALDO_CUENTA         double precision     null,
   -- revisado y aprovado por Marcos Escobar
   ESTADO_CUENTA        varchar(20)          not null default 'ACTIVO',
   constraint PK_CUENTAS primary key nonclustered (ID_CUENTA)
)
go

if exists (select 1 from  sys.extended_properties
           where major_id = object_id('CUENTAS') and minor_id = 0)
begin 
   declare @CurrentUser sysname 
select @CurrentUser = user_name() 
execute sp_dropextendedproperty 'MS_Description',  
   'user', @CurrentUser, 'table', 'CUENTAS' 
 
end 


select @CurrentUser = user_name() 
execute sp_addextendedproperty 'MS_Description',  
   'Unicamente entran aqu� los clientes.
   
   El identificador es el n�mero de cuenta, el cual es el nombre de usuario del perfil.', 
   'user', @CurrentUser, 'table', 'CUENTAS'
go

/*==============================================================*/
/* Table: MOVIMIENTOS                                           */
/*==============================================================*/
create table MOVIMIENTOS (
   ID_MOVIMIENTO        int                  identity,
   ID_TIPO_MOVIMIENTO   int                  null,
   CUENTA_ORIGEN_MOVIMIENTO varchar(30)          null,
   CUENTA_DESTINO_MOVIMIENTO varchar(30)          null,
   FECHA_MOVIMIENTO     datetime             null,
   VALOR_MOVIMIENTO     double precision     null,
   constraint PK_MOVIMIENTOS primary key nonclustered (ID_MOVIMIENTO)
)
go

/*==============================================================*/
/* Table: AGENCIAS (RF09, mashup: agencias con ubicacion)       */
/*==============================================================*/
create table AGENCIAS (
   ID_AGENCIA           int                  identity,
   NOMBRE_AGENCIA       varchar(120)         not null,
   DIRECCION_AGENCIA    varchar(255)         not null,
   LATITUD_AGENCIA      decimal(9,6)         not null,
   LONGITUD_AGENCIA     decimal(9,6)         not null,
   constraint PK_AGENCIAS primary key nonclustered (ID_AGENCIA)
)
go

/*==============================================================*/
/* Table: ESTABLECIMIENTOS (Parte Practica Dos, pagos QR)       */
/* Comercios que cobran con QR. La cuenta receptora recibe el   */
/* pago; en un sistema real debe ser una cuenta comercial       */
/* verificada.                                                  */
/*==============================================================*/
create table ESTABLECIMIENTOS (
   ID_ESTABLECIMIENTO   int                  identity,
   NOMBRE_COMERCIAL     varchar(150)         not null,
   IDENTIFICACION_TRIBUTARIA varchar(13)     not null,
   DIRECCION            varchar(200)         null,
   ACTIVO               bit                  not null default 1,
   ID_CUENTA_RECEPTORA  varchar(30)          not null,
   constraint PK_ESTABLECIMIENTOS primary key nonclustered (ID_ESTABLECIMIENTO),
   constraint AK_ESTABLECIMIENTOS_IDENT unique (IDENTIFICACION_TRIBUTARIA),
   constraint FK_ESTABLECIMIENTOS_CUENTAS foreign key (ID_CUENTA_RECEPTORA) references CUENTAS(ID_CUENTA)
)
go

/*==============================================================*/
/* Table: SOLICITUDES_PAGO_QR (RQ02, RQ08, RQ12)                */
/* Estados (Tabla 26): PENDIENTE, CONFIRMADO, EXPIRADO,         */
/* CANCELADO. Nunca se borra una solicitud.                     */
/*==============================================================*/
create table SOLICITUDES_PAGO_QR (
   ID_SOLICITUD         int                  identity,
   TOKEN                varchar(64)          not null,
   ID_ESTABLECIMIENTO   int                  not null,
   IMPORTE              decimal(18,2)        not null,
   FECHA_CREACION       datetime             not null default GETDATE(),
   FECHA_EXPIRACION     datetime             not null,
   ESTADO               varchar(20)          not null default 'PENDIENTE',
   constraint PK_SOLICITUDES_PAGO_QR primary key nonclustered (ID_SOLICITUD),
   constraint AK_SOLICITUDES_PAGO_QR_TOKEN unique (TOKEN),
   constraint FK_SOLICITUDES_PAGO_QR_ESTAB foreign key (ID_ESTABLECIMIENTO) references ESTABLECIMIENTOS(ID_ESTABLECIMIENTO),
   constraint CK_SOLICITUDES_PAGO_QR_IMPORTE check (IMPORTE > 0),
   constraint CK_SOLICITUDES_PAGO_QR_ESTADO check (ESTADO in ('PENDIENTE', 'CONFIRMADO', 'EXPIRADO', 'CANCELADO'))
)
go

/*==============================================================*/
/* Table: PAGOS_QR (RQ08, RQ10, RQ11)                           */
/* Un pago por solicitud (la columna ID_SOLICITUD es unica).    */
/* El movimiento del debito y credito queda en MOVIMIENTOS.     */
/*==============================================================*/
create table PAGOS_QR (
   ID_PAGO              int                  identity,
   REFERENCIA           uniqueidentifier     not null default NEWID(),
   ID_SOLICITUD         int                  not null,
   CUENTA_ORIGEN        varchar(30)          not null,
   CUENTA_DESTINO       varchar(30)          not null,
   IMPORTE              decimal(18,2)        not null,
   FECHA_PAGO           datetime             not null default GETDATE(),
   ESTADO               varchar(20)          not null default 'CONFIRMADO',
   constraint PK_PAGOS_QR primary key nonclustered (ID_PAGO),
   constraint AK_PAGOS_QR_REFERENCIA unique (REFERENCIA),
   constraint AK_PAGOS_QR_SOLICITUD unique (ID_SOLICITUD),
   constraint FK_PAGOS_QR_SOLICITUD foreign key (ID_SOLICITUD) references SOLICITUDES_PAGO_QR(ID_SOLICITUD),
   constraint FK_PAGOS_QR_ORIGEN foreign key (CUENTA_ORIGEN) references CUENTAS(ID_CUENTA),
   constraint FK_PAGOS_QR_DESTINO foreign key (CUENTA_DESTINO) references CUENTAS(ID_CUENTA),
   constraint CK_PAGOS_QR_IMPORTE check (IMPORTE > 0),
   constraint CK_PAGOS_QR_ESTADO check (ESTADO in ('CONFIRMADO'))
)
go

/*==============================================================*/
/* Table: MOVIMIENTO_TIPOS                                      */
/*==============================================================*/
create table MOVIMIENTO_TIPOS (
   ID_TIPO_MOVIMIENTO   int                  identity,
   NOMBRE_TIPO_MOVIMIENTO varchar(20)          null,
   DESCRIPCION_TIPO_MOVIMIENTO text                 null,
   ACCION_TIPO_MOVIMIENTO varchar(8)           null,
   constraint PK_MOVIMIENTO_TIPOS primary key nonclustered (ID_TIPO_MOVIMIENTO)
)
go

/*==============================================================*/
/* Table: PERFILES                                              */
/*==============================================================*/
create table PERFILES (
   ID_PERFIL            varchar(30)          not null,
   USERNAME_PERFIL      varchar(1024)        null,
   PASSWORD_PERFIL      varchar(1024)        null,
   constraint PK_PERFILES primary key nonclustered (ID_PERFIL),
   constraint AK_USERNAME_INDEX_PERFILES unique (USERNAME_PERFIL)
)
go

/*==============================================================*/
/* Table: USUARIOS                                              */
/*==============================================================*/
create table USUARIOS (
   ID_USUARIO           varchar(30)          not null,
   ID_TIPO_USUARIO      int                  null,
   NOMBRE_USUARIO       varchar(1024)        null,
   APELLIDO_USUARIO     varchar(1024)        null,
   ESTADO_USUARIO       varchar(1024)        null,
   DIRECCION_USUARIO    varchar(1024)        null,
   DNI_USUARIO          varchar(20)          null,
   constraint PK_USUARIOS primary key nonclustered (ID_USUARIO),
   constraint AK_DNI_INDEX_USUARIOS unique (DNI_USUARIO)
)
go

/*==============================================================*/
/* Table: USUARIO_TIPOS                                         */
/*==============================================================*/
create table USUARIO_TIPOS (
   ID_TIPO_USUARIO      int                  identity,
   NOMBRE_TIPO_USUARIO  varchar(1024)        null,
   DESCRIPCION_TIPO_USUARIO text                 null,
   ESTADO_TIPO_USUARIO  bit                  null,
   constraint PK_USUARIO_TIPOS primary key nonclustered (ID_TIPO_USUARIO)
)
go

alter table CUENTAS
   add constraint FK_CUENTAS_RELATIONS_USUARIOS foreign key (ID_CUENTA)
      references USUARIOS (ID_USUARIO)
go

alter table MOVIMIENTOS
   add constraint FK_MOVIMIEN_RELATIONS_USUARIOS foreign key (CUENTA_ORIGEN_MOVIMIENTO)
      references USUARIOS (ID_USUARIO)
go

alter table MOVIMIENTOS
   add constraint FK_MOVIMIEN_RELATIONS_CUENTAS foreign key (CUENTA_DESTINO_MOVIMIENTO)
      references CUENTAS (ID_CUENTA)
go

alter table MOVIMIENTOS
   add constraint FK_MOVIMIEN_RELATIONS_MOVIMIEN foreign key (ID_TIPO_MOVIMIENTO)
      references MOVIMIENTO_TIPOS (ID_TIPO_MOVIMIENTO)
go

alter table PERFILES
   add constraint FK_PERFILES_RELATIONS_USUARIOS foreign key (ID_PERFIL)
      references USUARIOS (ID_USUARIO)
go

alter table USUARIOS
   add constraint FK_USUARIOS_RELATIONS_USUARIO_ foreign key (ID_TIPO_USUARIO)
      references USUARIO_TIPOS (ID_TIPO_USUARIO)
go

