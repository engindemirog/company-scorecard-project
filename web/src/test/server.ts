import { setupServer } from "msw/node";

/** Testlerde API sahtesi (MSW). Her test kendi yanıtını `server.use(...)` ile verir. */
export const server = setupServer();
