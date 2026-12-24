# Slist

Simple lists

## TODO:

- Index
  - Add new list must be interactive.

- Lists
  - Select/deselect all.
  - Item change order.
  - Clone list.
  - Consider edit mode per whole list, instead of many buttons on items. This way UI would be more explorable and cleaner.

- Login
  - Add login error message when login fails.
  - Do validation.

- Register
  - Add separate registration page.
  - Do validation.

- Server:
  - Check all methods. They are supposed to check the user ;)
  - Enable Autoforgery.
  - Review auth
      - Cookie options.
      - Auth options.
  - Add mapping between DTOs and entities.
  - Item toggle endpoint should be `PUT`.
  - Page mtehods needs refactor.

- Tests
  - Make good logs. Currently, it only outputs DB logs by default (which are useless).
  - Consider not reseeding the DB so often. Mb use transactions?
