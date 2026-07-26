CREATE EXTENSION IF NOT EXISTS "pg_trgm";
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";

-- Full-text search support for product catalog
CREATE TEXT SEARCH CONFIGURATION IF NOT EXISTS english (COPY = pg_catalog.english);
