// One violation per rule for Java. Never compiled.
class Violations {
  void run(@RequestParam String target, String password, String name) {
    log.info("password {}", password);
    jdbc.sql("select * from t where name = '" + name + "'");
    client.get().uri(target);
    response.sendRedirect(request.getParameter("next"));
  }
}
