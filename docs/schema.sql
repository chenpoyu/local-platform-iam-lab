-- Public-safe reference schema for the Local Platform IAM Lab.
-- This is documentation-first SQL; adapt naming/types for your production RDBMS.

CREATE TABLE realms (
    id varchar(64) PRIMARY KEY,
    display_name varchar(160) NOT NULL,
    purpose text NOT NULL,
    user_registration_enabled boolean NOT NULL DEFAULT false
);

CREATE TABLE client_applications (
    id varchar(96) PRIMARY KEY,
    realm_id varchar(64) NOT NULL REFERENCES realms(id),
    display_name varchar(160) NOT NULL,
    public_client boolean NOT NULL DEFAULT true
);

CREATE TABLE client_redirect_uris (
    client_id varchar(96) NOT NULL REFERENCES client_applications(id),
    redirect_uri text NOT NULL,
    PRIMARY KEY (client_id, redirect_uri)
);

CREATE TABLE tenants (
    id varchar(96) PRIMARY KEY,
    display_name varchar(160) NOT NULL,
    region varchar(96) NOT NULL
);

CREATE TABLE accounts (
    id varchar(96) PRIMARY KEY,
    username varchar(120) NOT NULL UNIQUE,
    display_name varchar(160) NOT NULL,
    email varchar(255) NOT NULL,
    realm_id varchar(64) NOT NULL REFERENCES realms(id),
    account_type varchar(32) NOT NULL CHECK (account_type IN ('Human', 'Service')),
    enabled boolean NOT NULL DEFAULT true
);

-- Demo metadata used by the custom admin console.
-- Examples: tenant_id, resource_scope, relationship, blacklist_status,
-- blacklist_reason, blacklist_at. In production, blacklist/audit state is
-- usually modeled with dedicated tables and immutable audit records.
CREATE TABLE account_attributes (
    account_id varchar(96) NOT NULL REFERENCES accounts(id),
    attribute_key varchar(120) NOT NULL,
    attribute_value text NOT NULL,
    PRIMARY KEY (account_id, attribute_key)
);

CREATE TABLE roles (
    id varchar(96) PRIMARY KEY,
    display_name varchar(160) NOT NULL,
    description text NOT NULL,
    scope varchar(32) NOT NULL CHECK (scope IN ('Platform', 'Tenant', 'Resource', 'Service'))
);

CREATE TABLE permissions (
    id varchar(160) PRIMARY KEY,
    resource varchar(120) NOT NULL,
    action varchar(64) NOT NULL,
    description text NOT NULL,
    UNIQUE (resource, action)
);

CREATE TABLE account_role_assignments (
    account_id varchar(96) NOT NULL REFERENCES accounts(id),
    role_id varchar(96) NOT NULL REFERENCES roles(id),
    tenant_id varchar(96) NULL REFERENCES tenants(id),
    resource_type varchar(64) NULL,
    resource_id varchar(120) NULL,
    source varchar(160) NOT NULL
);

CREATE UNIQUE INDEX pk_account_role_assignments
    ON account_role_assignments (
        account_id,
        role_id,
        COALESCE(tenant_id, ''),
        COALESCE(resource_type, ''),
        COALESCE(resource_id, '')
    );

CREATE TABLE role_permission_grants (
    role_id varchar(96) NOT NULL REFERENCES roles(id),
    permission_id varchar(160) NOT NULL REFERENCES permissions(id),
    condition varchar(64) NOT NULL CHECK (condition IN ('None', 'SameTenant', 'AssignedResource', 'GuardianOfStudent')),
    description text NOT NULL,
    PRIMARY KEY (role_id, permission_id, condition)
);

CREATE TABLE account_resource_relationships (
    account_id varchar(96) NOT NULL REFERENCES accounts(id),
    relation varchar(64) NOT NULL,
    tenant_id varchar(96) NOT NULL REFERENCES tenants(id),
    resource_type varchar(64) NOT NULL,
    resource_id varchar(120) NOT NULL,
    PRIMARY KEY (account_id, relation, tenant_id, resource_type, resource_id)
);

CREATE INDEX ix_account_role_assignments_tenant
    ON account_role_assignments (tenant_id, role_id);

CREATE INDEX ix_account_resource_relationships_resource
    ON account_resource_relationships (tenant_id, resource_type, resource_id);

CREATE INDEX ix_account_attributes_key_value
    ON account_attributes (attribute_key, attribute_value);

-- Admin console operation mapping:
-- - Member profile: updates accounts and account_attributes.
-- - Blacklist: sets accounts.enabled=false and stores blacklist_* attributes.
-- - Role assignment/revoke: upserts or deletes account_role_assignments.
-- - Resource relationship add/remove: upserts or deletes account_resource_relationships.
-- - Access testing: evaluates accounts, account_role_assignments,
--   role_permission_grants, permissions, and account_resource_relationships.
