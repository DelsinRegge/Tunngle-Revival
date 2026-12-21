CREATE TABLE chat_members(
 slot INTEGER PRIMARY KEY CHECK(slot BETWEEN 1 AND 64),
 sid TEXT UNIQUE NOT NULL,
 session_hash TEXT UNIQUE NOT NULL,
 crew TEXT NOT NULL,
 label TEXT NOT NULL COLLATE NOCASE,
 room INTEGER NOT NULL DEFAULT 0,
 seen INTEGER NOT NULL,
 period INTEGER NOT NULL DEFAULT 0,
 budget INTEGER NOT NULL DEFAULT 0,
 UNIQUE(crew,label)
);
--> statement-breakpoint
CREATE TABLE chat_messages(
 seq INTEGER PRIMARY KEY AUTOINCREMENT,
 crew TEXT NOT NULL,
 label TEXT NOT NULL,
 slot INTEGER NOT NULL,
 dest TEXT NOT NULL,
 room INTEGER NOT NULL,
 kind TEXT NOT NULL CHECK(kind IN ('dm','say','event','topic')),
 body TEXT NOT NULL,
 expires INTEGER NOT NULL
);
--> statement-breakpoint
CREATE INDEX idx_chat_expiry ON chat_messages(expires);
--> statement-breakpoint
CREATE INDEX idx_chat_room ON chat_messages(crew,seq);
