CREATE TABLE roles (
    role_id     SERIAL,
    role_name   VARCHAR(50)  NOT NULL,
    description VARCHAR(250),
    CONSTRAINT pk_roles PRIMARY KEY (role_id),
    CONSTRAINT uq_roles_role_name UNIQUE (role_name)
);

CREATE TABLE users (
    user_id       SERIAL,
    username      VARCHAR(100) NOT NULL,
    full_name     VARCHAR(150) NOT NULL,
    email         VARCHAR(150) NOT NULL,
    password_hash TEXT         NOT NULL,
    role_id       INT          NOT NULL,
    is_active     BOOLEAN      NOT NULL DEFAULT TRUE,
    created_at    TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT pk_users PRIMARY KEY (user_id),
    CONSTRAINT uq_users_username UNIQUE (username),
    CONSTRAINT uq_users_email UNIQUE (email),
    CONSTRAINT fk_users_roles FOREIGN KEY (role_id)
        REFERENCES roles (role_id) ON DELETE RESTRICT
);

CREATE TABLE customers (
    customer_id   SERIAL,
    customer_name VARCHAR(150) NOT NULL,
    tax_number    VARCHAR(20),
    is_active     BOOLEAN      NOT NULL DEFAULT TRUE,
    created_at    TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT pk_customers PRIMARY KEY (customer_id),
    CONSTRAINT uq_customers_tax_number UNIQUE (tax_number),
    CONSTRAINT ck_customers_name_len CHECK (char_length(trim(customer_name)) >= 2)
);

CREATE TABLE customer_contacts (
    contact_id   SERIAL,
    customer_id  INT          NOT NULL,
    contact_name VARCHAR(120) NOT NULL,
    is_primary   BOOLEAN      NOT NULL DEFAULT FALSE,
    CONSTRAINT pk_customer_contacts PRIMARY KEY (contact_id),
    CONSTRAINT uq_customer_contacts_name UNIQUE (customer_id, contact_name),
    CONSTRAINT fk_customer_contacts_customers FOREIGN KEY (customer_id)
        REFERENCES customers (customer_id) ON DELETE CASCADE
);

CREATE TABLE contact_channels (
    channel_id    SERIAL,
    contact_id    INT          NOT NULL,
    channel_type  VARCHAR(20)  NOT NULL,
    channel_value VARCHAR(150) NOT NULL,
    is_primary    BOOLEAN      NOT NULL DEFAULT FALSE,
    CONSTRAINT pk_contact_channels PRIMARY KEY (channel_id),
    CONSTRAINT uq_contact_channels_value UNIQUE (contact_id, channel_type, channel_value),
    CONSTRAINT ck_contact_channels_type CHECK (channel_type IN ('EMAIL', 'PHONE')),
    CONSTRAINT fk_contact_channels_customer_contacts FOREIGN KEY (contact_id)
        REFERENCES customer_contacts (contact_id) ON DELETE CASCADE
);

CREATE TABLE providers (
    provider_id   SERIAL,
    provider_name VARCHAR(150) NOT NULL,
    support_email VARCHAR(150),
    website       VARCHAR(200),
    description   VARCHAR(250),
    CONSTRAINT pk_providers PRIMARY KEY (provider_id),
    CONSTRAINT uq_providers_name UNIQUE (provider_name)
);

CREATE TABLE products (
    product_id        SERIAL,
    provider_id       INT            NOT NULL,
    product_name      VARCHAR(150)   NOT NULL,
    category          VARCHAR(80)    NOT NULL DEFAULT 'Software',
    annual_list_price NUMERIC(10, 2) NOT NULL DEFAULT 0,
    description       VARCHAR(250),
    CONSTRAINT pk_products PRIMARY KEY (product_id),
    CONSTRAINT uq_products_provider_name UNIQUE (provider_id, product_name),
    CONSTRAINT ck_products_price CHECK (annual_list_price >= 0),
    CONSTRAINT fk_products_providers FOREIGN KEY (provider_id)
        REFERENCES providers (provider_id) ON DELETE RESTRICT
);

CREATE TABLE licenses (
    license_id         SERIAL,
    customer_id        INT          NOT NULL,
    product_id         INT          NOT NULL,
    created_by_user_id INT,
    license_key        VARCHAR(100),
    seat_count         INT          NOT NULL DEFAULT 1,
    start_date         DATE         NOT NULL,
    end_date           DATE         NOT NULL,
    is_active          BOOLEAN      NOT NULL DEFAULT TRUE,
    CONSTRAINT pk_licenses PRIMARY KEY (license_id),
    CONSTRAINT uq_licenses_license_key UNIQUE (license_key),
    CONSTRAINT ck_licenses_seat_count CHECK (seat_count > 0),
    CONSTRAINT fk_licenses_customers FOREIGN KEY (customer_id)
        REFERENCES customers (customer_id) ON DELETE RESTRICT,
    CONSTRAINT fk_licenses_products FOREIGN KEY (product_id)
        REFERENCES products (product_id) ON DELETE RESTRICT,
    CONSTRAINT fk_licenses_users FOREIGN KEY (created_by_user_id)
        REFERENCES users (user_id) ON DELETE SET NULL
);

CREATE TABLE license_assignments (
    license_id      INT         NOT NULL,
    contact_id      INT         NOT NULL,
    assignment_role VARCHAR(50) NOT NULL DEFAULT 'User',
    assigned_at     DATE        NOT NULL DEFAULT CURRENT_DATE,
    CONSTRAINT pk_license_assignments PRIMARY KEY (license_id, contact_id),
    CONSTRAINT fk_license_assignments_licenses FOREIGN KEY (license_id)
        REFERENCES licenses (license_id) ON DELETE CASCADE,
    CONSTRAINT fk_license_assignments_customer_contacts FOREIGN KEY (contact_id)
        REFERENCES customer_contacts (contact_id) ON DELETE CASCADE
);

CREATE TABLE notification_types (
    notification_type_id SERIAL,
    code                 VARCHAR(40)  NOT NULL,
    title                VARCHAR(150) NOT NULL,
    description          VARCHAR(250) NOT NULL,
    CONSTRAINT pk_notification_types PRIMARY KEY (notification_type_id),
    CONSTRAINT uq_notification_types_code UNIQUE (code)
);

CREATE TABLE mail_logs (
    mail_log_id          SERIAL,
    customer_id          INT,
    license_id           INT,
    notification_type_id INT          NOT NULL,
    recipient_email      VARCHAR(150) NOT NULL,
    subject              VARCHAR(250) NOT NULL,
    html_body            TEXT         NOT NULL,
    sent_at              TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    is_success           BOOLEAN      NOT NULL DEFAULT FALSE,
    error_message        TEXT,
    CONSTRAINT pk_mail_logs PRIMARY KEY (mail_log_id),
    CONSTRAINT ck_mail_logs_single_owner CHECK (customer_id IS NULL OR license_id IS NULL),
    CONSTRAINT fk_mail_logs_customers FOREIGN KEY (customer_id)
        REFERENCES customers (customer_id) ON DELETE SET NULL,
    CONSTRAINT fk_mail_logs_licenses FOREIGN KEY (license_id)
        REFERENCES licenses (license_id) ON DELETE SET NULL,
    CONSTRAINT fk_mail_logs_notification_types FOREIGN KEY (notification_type_id)
        REFERENCES notification_types (notification_type_id) ON DELETE RESTRICT
);

CREATE TABLE provider_specialists (
    user_id        INT  NOT NULL,
    provider_id    INT  NOT NULL,
    assigned_since DATE NOT NULL DEFAULT CURRENT_DATE,
    CONSTRAINT pk_provider_specialists PRIMARY KEY (user_id),
    CONSTRAINT fk_provider_specialists_users FOREIGN KEY (user_id)
        REFERENCES users (user_id) ON DELETE CASCADE,
    CONSTRAINT fk_provider_specialists_providers FOREIGN KEY (provider_id)
        REFERENCES providers (provider_id) ON DELETE RESTRICT
);

CREATE TABLE customer_specialists (
    customer_id INT  NOT NULL,
    user_id     INT  NOT NULL,
    assigned_at DATE NOT NULL DEFAULT CURRENT_DATE,
    CONSTRAINT pk_customer_specialists PRIMARY KEY (customer_id, user_id),
    CONSTRAINT fk_customer_specialists_customers FOREIGN KEY (customer_id)
        REFERENCES customers (customer_id) ON DELETE CASCADE,
    CONSTRAINT fk_customer_specialists_provider_specialists FOREIGN KEY (user_id)
        REFERENCES provider_specialists (user_id) ON DELETE CASCADE
);
